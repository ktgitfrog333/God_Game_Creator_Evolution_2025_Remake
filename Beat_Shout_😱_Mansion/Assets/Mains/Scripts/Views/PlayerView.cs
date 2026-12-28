using CriWare;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Mains.Commons;
using Mains.External;
using Mains.Manager;
using Mains.ViewModels;
using R3;
using R3.Triggers;
using Rewired;
using Selects.Views;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Universal.Commons;
using Universal.SteamWorks;
using Universal.Utilities;

namespace Mains.Views
{
    /// <summary>
    /// プレイヤーのビュー
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerView : MonoBehaviour, IDidStartProvider, Selects.Views.IDidStartProvider
    {
        [Header("全パート共通")]
        [SerializeField] private InteractionPartTable 探索_シャウトチャンス_リズムパート情報管理テーブル;
        /// <summary>プレイヤーの設定</summary>
        [SerializeField] private PlayerSettrings settings;
        [Header("探索パート／シャウトチャンスパート")]
        /// <summary>キャラクター移動制御</summary>
        [SerializeField] private CharacterController characterController;
        [SerializeField] private float トップ_移動速度;
        [SerializeField] private float 視点速度補正;
        [SerializeField] private float 重力 = 9.81f;
        [SerializeField] private float ロー_切り替え時間_秒;
        [SerializeField] private float ロー_歩幅;
        [SerializeField] private float トップ_歩幅;
        [SerializeField] private PlayerShoutChanceTable シャウトチャンスパートの共通パラメータ管理用テーブル;
        /// <summary>プレイヤーのビューモデル</summary>
        private PlayerViewModel _playerViewModel;
        /// <summary>地面との距離</summary>
        [SerializeField] private float distanceToGround;
        /// <summary>接地判定の対象レイヤー</summary>
        [SerializeField] private LayerMask groundLayerMask;
        /// <summary>カメラ視線用のトランスフォーム</summary>
        [SerializeField] private Transform headTrans;
        /// <summary>カメラ視線用のトランスフォーム</summary>
        public Transform HeadTrans => headTrans;
        /// <summary>リージョン切り替え用のトリガー</summary>
        [SerializeField] private LayerMask regionSwitchTrigger;
        /// <summary>リスナー検知用のトリガー</summary>
        [SerializeField] private Collider hitTriggerListener;
        [Header("リズムパート")]
        [SerializeField] private PlayerRhythmStruct リズムパートで使用するプレイヤープロパティ;
        /// <summary>シロさんのコンポーネントへアクセスするAPI</summary>
        private Script_xyloApi _script_XyloApi;
        /// <summary>Start完了を通知するObservable（Trueになったら1度だけ発火）</summary>
        private Subject<Unit> _didStartAsObservable = new Subject<Unit>();
        /// <summary>吸気入力監視用_ボタン</summary>
        private bool _isInhaling;
        /// <summary>吸気入力監視用_LRトリガー</summary>
        private bool _isDualInhaling;
        /// <summary>ボタン入力によるマイク入力時間</summary>
        private float _shoutNoteMicTimer;
        /// <summary>現在のY軸回転角度 (左右回転)</summary>
        private float _currentYaw;
        /// <summary>プレイヤーのシャウト判定用レイの距離</summary>
        /// <see cref="PlayerTable.rayLengthDefault"/>
        /// <remarks>初期値は上記をセット</remarks>
        private float _rayLength;
        /// <summary>プレイヤーのテーブル</summary>
        public PlayerTable PlayerTable => settings.playerTable;
        /// <summary>ヒット判定の再利用バッファ</summary>
        private RaycastHit[] _hitBufferToPoltergeistAddSePlayer = new RaycastHit[32];
        /// <summary>現在フレームにヒットしたオブジェクトのセット</summary>
        private HashSet<Transform> _currentHitSetToPoltergeistAddSePlayer = new HashSet<Transform>();
        /// <summary>シャウトチャンスレンジ検知</summary>
        private List<Transform> _shoutChanceRangesToPoltergeistAddSePlayer = new List<Transform>();
        /// <summary>シャウト成功判定タイマー</summary>
        private System.IDisposable _shoutSuccessedDisposable;
        /// <summary>R3のリソース管理</summary>
        private DisposableBag _disposableBag = new DisposableBag();

        private void Reset()
        {
            if (characterController == null)
                characterController = GetComponent<CharacterController>();
            if (リズムパートで使用するプレイヤープロパティ.spotLightLight == null)
                リズムパートで使用するプレイヤープロパティ.spotLightLight = GetComponentInChildren<Light>();
            if (リズムパートで使用するプレイヤープロパティ.elbow == null)
                リズムパートで使用するプレイヤープロパティ.elbow = transform.GetChild(0).GetChild(0);
            if (リズムパートで使用するプレイヤープロパティ.spotLightLightTrans == null)
                リズムパートで使用するプレイヤープロパティ.spotLightLightTrans = transform.GetChild(0).GetChild(0).GetChild(0).GetChild(0).GetChild(0);
            if (リズムパートで使用するプレイヤープロパティ.hitTrigger == null)
                リズムパートで使用するプレイヤープロパティ.hitTrigger = transform.GetChild(1).GetComponent<SphereCollider>();
            foreach (Transform child in transform)
            {
                if (child.name.Equals("Head"))
                {
                    if (headTrans == null)
                        headTrans = child;
                    foreach (Transform item in child)
                    {
                        if (item.name.Equals("Elbow"))
                        {
                            foreach (Transform item1 in item)
                            {
                                if (item1.name.Equals("Arm"))
                                {
                                    foreach (Transform item2 in item1)
                                    {
                                        if (item2.name.Equals("FlashLight"))
                                        {
                                            var set = settings;
                                            if (set.FlashLight == null)
                                                set.FlashLight = item2;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                if (child.name.Equals("HitTriggerListener"))
                {
                    if (hitTriggerListener == null)
                        hitTriggerListener = child.GetComponent<Collider>();
                }
            }
        }

        private void Start()
        {
            var set = settings;
            _script_XyloApi = new Script_xyloApi();
            var api = _script_XyloApi;
            var playerShoutChanceTable = シャウトチャンスパートの共通パラメータ管理用テーブル;
            // 着地した瞬間も足音を鳴らす
            ReactiveProperty<bool> isGrounded = new();
            isGrounded.DistinctUntilChanged()
                .Where(x => x)
                .Subscribe(_ =>
                {
                    _script_XyloApi.PlayFootStep();
                })
                .AddTo(ref _disposableBag);
            _playerViewModel = new(探索_シャウトチャンス_リズムパート情報管理テーブル);
            float lastFixedTimeForGrounded = 0f;
            // プレイヤーのカスタマイズテーブル
            var customizeTable = set.playerCustomizeTable;
            customizeTable.Initialize();
            Observable.EveryUpdate()
                .Where(_ => Time.time - lastFixedTimeForGrounded >= Time.fixedDeltaTime) // FixedUpdateと同じタイミング
                .Subscribe(_ =>
                {
                    lastFixedTimeForGrounded = Time.time; // 次の実行タイミングを記録
                    isGrounded.Value = _playerViewModel.IsGrounded(characterController, distanceToGround, groundLayerMask, customizeTable.GroundTagDictionary, api);
                })
                .AddTo(ref _disposableBag);
            // 正面移動かどうかのステータス管理
            ReactiveProperty<bool> isMovingForward = new ReactiveProperty<bool>();
            // 移動距離が一定の長さを超えた場合に足音を鳴らす
            ReactiveProperty<float> walkingDistance = new();
            walkingDistance.Where(x => (isMovingForward.Value ? トップ_歩幅 : ロー_歩幅) < x)
                .Subscribe(_ =>
                {
                    _script_XyloApi.PlayFootStep();
                    walkingDistance.Value = 0f;
                })
                .AddTo(ref _disposableBag);
            // ステータスに応じて移動速度を変更する
            ReactiveCommand<int> moveState = new ReactiveCommand<int>();
            moveState.Pairwise()
                .Where(x => x.Previous != x.Current)
                .Subscribe(x =>
                {
                    switch (x.Current)
                    {
                        case 0:
                            walkingDistance.Value = 0f;

                            break;
                    }
                })
                .AddTo(ref _disposableBag);
            // 歩いている間（移動入力）の時間
            ReactiveProperty<float> walkingTime = new ReactiveProperty<float>();
            walkingTime.Subscribe(x =>
            {
                // 計測時間に応じてステータスを変更する
                if (ロー_切り替え時間_秒 < x)
                    // ロー
                    moveState.Execute(1);
                else
                    // 停止
                    moveState.Execute(0);
            })
            .AddTo(ref _disposableBag);
            // CharacterControllerからの位置情報を監視して移動距離を更新する
            float lastFixedTime = 0f;
            Vector3 previousPosition = Vector3.zero;
            Observable.EveryUpdate()
                .Where(_ => characterController.enabled &&
                    Time.time - lastFixedTime >= Time.fixedDeltaTime) // FixedUpdateと同じタイミング
                .Subscribe(_ =>
                {
                    lastFixedTime = Time.time; // 次の実行タイミングを記録
        
                    Vector3 currentPosition = characterController.transform.position;
                    float deltaDistance = (previousPosition - currentPosition).sqrMagnitude;
        
                    if (deltaDistance > 0.0001f && isGrounded.Value) // 微小な変化を無視
                    {
                        walkingDistance.Value += deltaDistance;
                    }
                    else
                    {
                        walkingDistance.Value = 0f;
                    }

                    previousPosition = currentPosition;
                })
                .AddTo(ref _disposableBag);
            var trans = transform;
            // Rewiredによる入力管理
            // Assets/Universal/Scripts/Prefabs/Rewired Input Manager.prefab
            // プレイヤーへキーボードやコントローラー操作を割り当てる場合は
            // 当該プレハブから実施すること（シーンからの変更は適用されない）
            var player = ReInput.players.GetPlayer(0);
            // 現在のY軸回転角度 (左右回転)
            _currentYaw = headTrans.rotation.eulerAngles.y;
            // 現在のX軸回転角度 (上下回転)
            float currentPitch = headTrans.rotation.eulerAngles.x;
            // ターゲットとなるポルターガイストビュー
            PoltergeistView poltergeistView = null;
            FollowPlayerCameraView followPlayerCameraView = null;
            Observable.EveryUpdate()
                .Select(_ => FindAnyObjectByType<FollowPlayerCameraView>())
                .Where(x => x != null)
                .Take(1)
                .Subscribe(x =>
                {
                    followPlayerCameraView = x;
                })
                .AddTo(ref _disposableBag);
            ReactiveProperty<int> movePlayerAndpoltergeistProcessCnt = new ReactiveProperty<int>();
            // [シャウト成功インタラクション] 下記の3つの購読を監視
            //  3-a. プレイヤー移動アニメーション
            //  3-b. プレイヤー回転アニメーション
            //  3-c. 家具移動アニメーション
            movePlayerAndpoltergeistProcessCnt.Where(x => 3 == x)
                .Subscribe(_ =>
                {
                    // [シャウト成功インタラクション] 4. 後処理
                    characterController.enabled = true;
                    StartCoroutine(poltergeistView.DoPlayFloaterAnimation());
                    _playerViewModel.SetIsCompletedBurstGhosts(false);
                    poltergeistView = null;
                    if (followPlayerCameraView != null)
                    {
                        StartCoroutine(followPlayerCameraView.AsyncDeleteFollowAndLookAt());
                    }
                    movePlayerAndpoltergeistProcessCnt.Value = 0;
                })
                .AddTo(ref _disposableBag);
            // 頭の高さローカル位置を保存
            Vector3 originHeadTransLocalPosition = headTrans.localPosition;
            // リズムパートの位置まで移動する
            Observable.EveryUpdate()
                .Select(_ => _playerViewModel.IsCompletedBurstGhosts)
                .Where(x => x != null)
                .Take(1)
                .Subscribe(x =>
                {
                    x.Where(x => x)
                        .Subscribe(x =>
                        {
                            // [シャウト成功インタラクション] 3. プレイヤー移動させる処理
                            if (poltergeistView != null)
                            {
                                characterController.enabled = false;
                                // [シャウト成功インタラクション] 3-a. プレイヤー移動アニメーション
                                trans.DOMove(poltergeistView.RhythmPartPosition, 1f)
                                    .OnComplete(() =>
                                    {
                                        movePlayerAndpoltergeistProcessCnt.Value++;
                                    });
                                // [シャウト成功インタラクション] 3-b. プレイヤー回転アニメーション
                                Observable.Create<bool>(observer =>
                                {
                                    StartCoroutine(LookAtLoopPoltergeist(observer, headTrans, poltergeistView.transform, 1f));

                                    return Disposable.Empty;
                                })
                                    .Subscribe(_ =>
                                    {
                                        headTrans.eulerAngles = poltergeistView.RhythmPartEulerAngles;
                                        _currentYaw = headTrans.eulerAngles.y;
                                        movePlayerAndpoltergeistProcessCnt.Value++;
                                    })
                                    .AddTo(ref _disposableBag);
                                Observable.Create<bool>(observer =>
                                {
                                    // [シャウト成功インタラクション] 3-c. 家具移動アニメーション
                                    StartCoroutine(poltergeistView.PlayMovePositionAnimation(observer, trans));

                                    return Disposable.Empty;
                                })
                                    .Subscribe(_ =>
                                    {
                                        movePlayerAndpoltergeistProcessCnt.Value++;
                                    })
                                    .AddTo(ref _disposableBag);
                                // [シャウト成功インタラクション] 3-d. プレイヤーの頭の高さをリズムパート用に変更
                                var localPosition = headTrans.localPosition;
                                headTrans.localPosition = new Vector3(localPosition.x, リズムパートで使用するプレイヤープロパティ.headHeight, localPosition.z);
                            }
                        })
                        .AddTo(ref _disposableBag);
                })
                .AddTo(ref _disposableBag);
            // 重力管理用のVelocity
            Vector3 velocity = Vector3.zero;
            _playerViewModel.SetPlayerTransform(transform);
            // ステージ開始演出のシーケンサ
            var sequencer = set.startDirectionSequencer;
            // チュートリアルモードか
            bool isTutorial = false;
            // セレクトシーンのみ
            var currentSceneName = SceneManager.GetActiveScene().name;
            if (currentSceneName.Equals(settings.targetSceneName))
            {
                ResourcesUtility utility = new ResourcesUtility();
                UserBean userBean = utility.LoadSaveDatasJsonOfUserBean(ConstResorcesNames.USER_DATA);
                bool isNormal = TutorialConditionEvaluator.ShouldSkip(userBean);
                if (isNormal)
                {
                    var sceneIdx = userBean.sceneIdx;
                    bool isMove = sceneIdx < 5;
                    if (isMove)
                    {
                        _playerViewModel.StartPointTrans.Where(x => x != null)
                            .Take(1)
                            .Subscribe(startTrans =>
                            {
                                MoveToPoint(startTrans, false, trans, headTrans, characterController, ref _currentYaw, sequencer, this.GetCancellationTokenOnDestroy());
                            })
                            .AddTo(ref _disposableBag);
                    }
                }
                else
                {
                    isTutorial = true;
                }
                _playerViewModel.SetPlayerFlashLight(settings.FlashLight);
            }
            // チュートリアルモード以外の場合：
            //  [キャラクターコントローラー]：無効⇒演出⇒有効
            //  [Rewiredのデフォルトコントローラーマップ]：無効⇒演出⇒有効
            // チュートリアルモードの場合：
            //  [キャラクターコントローラー]：無効⇒演出⇒有効
            //  [Rewiredのデフォルトコントローラーマップ]：未設定（※チュートリアル側のロジックに委ねる）
            sequencer.SetDoPreProcessDelegate(
                (characterControllerEnabled, characterController, playerEnabled, player) => SetPlayerController(characterControllerEnabled, characterController, playerEnabled, player),
                false,
                characterController,
                !isTutorial ? 1 : 0,
                player,
                this.GetCancellationTokenOnDestroy()
            ).Forget();
            sequencer.SetDoPostProcessDelegate(
                (characterControllerEnabled, characterController, playerEnabled, player) => SetPlayerController(characterControllerEnabled, characterController, playerEnabled, player),
                true,
                !isTutorial ? 2 : 0,
                this.GetCancellationTokenOnDestroy()
            ).Forget();
            // シャウトが成功したポジション
            Vector3? successShoutPosition = null;
            // シャウトが成功したオイラー角度
            Vector3? successShoutEulerAngles = null;
            // 恐怖値のカウントを停止する
            bool isStopHorrorCount = false;
            // 視界ジャック用ゴースト
            Transform targetGhost = null;
            _playerViewModel.TargetGhost.Subscribe(x =>
            {
                targetGhost = x;
            })
                .AddTo(ref _disposableBag);
            // フェードイメージのビュー
            ReactiveProperty<FadeImageView> fadeImageView = new ReactiveProperty<FadeImageView>();
            // フェードイメージのビュー（セレクトシーン用）
            ReactiveProperty<Selects.Views.FadeImageView> selectsFadeImageView = new ReactiveProperty<Selects.Views.FadeImageView>();
            Observable.EveryUpdate()
                .Select(_ => _playerViewModel.InteractionPart)
                .Where(x => x != null)
                .Take(1)
                .Subscribe(x =>
                {
                    System.IDisposable observablePlayerControllerDisposable = null;
                    System.IDisposable observableTake1PlayerControllerDisposable = null;
                    System.IDisposable observableLightControllerDisposable = null;
                    System.IDisposable observableUpdateIsFailedDisposable = null;
                    System.IDisposable observableIsFailedDisposable = null;
                    System.IDisposable observableTargetCrossPositionDisposable = null;
                    System.IDisposable volumeLevelReactiveDisposable = null;
                    System.IDisposable interactionPartDisposable = null;
                    Camera mainCamera = null;
                    // 実績解除用のステージ開始タイマー起動済みフラグ（⑩）
                    ReactiveProperty<bool> isOnlyOnStageStart = new ReactiveProperty<bool>();
                    interactionPartDisposable = x.Pairwise()
                        .Subscribe(part =>
                        {
                            // None⇒探索（1. 探索、シャウト用の操作）
                            // リズム⇒探索（1. 探索、シャウト用の操作）
                            bool isNormalCtrl = part.Previous.Equals(InteractionPart.None) &&
                                    part.Current.Equals(InteractionPart.Search) ||
                                part.Previous.Equals(InteractionPart.Rhythm) &&
                                    part.Current.Equals(InteractionPart.Search);
                            // シャウトチャンス⇒リズム（2. リズムパート用の操作）
                            bool isRhythmCtrl = part.Previous.Equals(InteractionPart.ShoutChance) &&
                                part.Current.Equals(InteractionPart.Rhythm);
                            // 上記以外 探索⇔シャウトチャンス（変更無し）

                            if (isNormalCtrl &&
                                !isRhythmCtrl)
                            {
                                // 2. リズムパート用の操作の監視を破棄
                                observableTake1PlayerControllerDisposable?.Dispose();
                                observableLightControllerDisposable?.Dispose();
                                observableUpdateIsFailedDisposable?.Dispose();
                                observableIsFailedDisposable?.Dispose();
                                observableTargetCrossPositionDisposable?.Dispose();
                                // 1. 探索、シャウト用の操作
                                observablePlayerControllerDisposable = Observable.EveryUpdate()
                                    .Where(_ => characterController.enabled && Camera.main != null)
                                    .Subscribe(_ =>
                                    {
                                        // プレイヤーの移動入力
                                        float moveX = player.GetAxis("MoveHorizontal");
                                        float moveZ = player.GetAxis("MoveVertical");
                                        if (0f < Mathf.Abs(moveX) ||
                                            0f < Mathf.Abs(moveZ))
                                        {
                                            walkingTime.Value += Time.deltaTime;
                                        }
                                        else
                                        {
                                            walkingTime.Value = 0f;
                                        }
                                        // 移動方向のベクトル
                                        Vector3 moveInput = new Vector3(moveX, 0, moveZ).normalized;
                                        Vector3 moveDirection = Quaternion.Euler(0f, _currentYaw, 0f) * moveInput;

                                        // カメラの正面方向
                                        if (mainCamera == null)
                                        {
                                            mainCamera = Camera.main;
                                        }
                                        Vector3 cameraForward = mainCamera.transform.forward;
                                        cameraForward.y = 0; // 水平成分のみ使用
                                        cameraForward.Normalize();

                                        // 進行方向とカメラの向きの角度を求める
                                        float angle = Vector3.Angle(cameraForward, moveDirection);
                                        // 正面移動判定（30度以内なら正面移動）
                                        isMovingForward.Value = (angle < 130f);
                                        // 角度に応じた移動速度の補正値（0°のとき1倍、180°のとき0.5倍など）
                                        float speedMultiplier = Mathf.Lerp(1f, 0.5f, angle / 180f);

                                        // 移動速度に補正をかける
                                        float adjustedMoveSpeed = トップ_移動速度 * speedMultiplier;

                                        // 実際の移動ベクトル
                                        Vector3 move = moveDirection * adjustedMoveSpeed;
                                        // 重力処理（Move()の前に適用）
                                        if (!isGrounded.Value)
                                        {
                                            velocity.y -= 重力 * Time.deltaTime;
                                        }
                                        else
                                        {
                                            velocity.y = 0; // 地面にいる場合、Y方向の速度をリセット
                                        }
                                        characterController.Move((move + velocity) * Time.deltaTime);
                                        // Move()の後にCharacterControllerの接地状態を確認
                                        // CharacterController.isGroundedはMove()の後に自動的に更新されるため、より正確
                                        if (!characterController.isGrounded)
                                        {
                                            // 実際に接地していない場合は、次のフレームで確実に落下させるためvelocity.yを更新
                                            // 接地していない場合、velocity.yが正の値（上昇中）でない限り、重力を適用
                                            if (velocity.y <= 0)
                                            {
                                                velocity.y -= 重力 * Time.deltaTime;
                                            }
                                        }
                                        else
                                        {
                                            // 接地している場合は速度をリセット（下向きの速度のみ）
                                            if (velocity.y < 0)
                                            {
                                                velocity.y = 0;
                                            }
                                        }
                                        // 視点移動入力
                                        AjustHeadEulerAnglesXY(targetGhost, headTrans, player, ref _currentYaw, ref currentPitch, 視点速度補正);

                                        // 回転を適用
                                        headTrans.rotation = Quaternion.Euler(currentPitch, _currentYaw, 0f);

                                        bool isSwitchPart = player.GetButtonDown("SwitchPart");
                                        _playerViewModel.SetIsSwitchPart(isSwitchPart);
                                        if (!isStopHorrorCount)
                                        {
                                            _playerViewModel.AddHorrorCount(1f * Time.deltaTime);
                                        }

                                        if (!isOnlyOnStageStart.CurrentValue)
                                        {
                                            isOnlyOnStageStart.Value = true;

                                            // 実績「⑩青いおばけもビックリ！（ステージに入ってN秒以内におばけを驚かせたorN秒以内にステージクリア）」を解除
                                            SteamAchievementManager.Instance?.OnStageStart();
                                        }
                                    })
                                    .AddTo(ref _disposableBag);
                                _playerViewModel.SetIsLockedUpdateHealthPoint(false);
                            }
                            else if (isRhythmCtrl)
                            {
                                // 1. 探索、シャウト用の操作の監視を破棄
                                observablePlayerControllerDisposable?.Dispose();
                                volumeLevelReactiveDisposable?.Dispose();
                                // 2. リズムパート用の操作
                                //  X軸、Y軸（重力）、Z軸の位置移動は不可。
                                //  コントローラーの場合は右スティック操作が左スティック操作に変わる。カメラの位置、角度の自動追尾が不可となり、固定となる。
                                observableTake1PlayerControllerDisposable = Observable.EveryUpdate()
                                    .Select(_ => _playerViewModel.TargetCrossPosition)
                                    .Where(x => x != null)
                                    .Take(1)
                                    .Subscribe(x =>
                                    {
                                        observableTargetCrossPositionDisposable = x.Subscribe(position =>
                                        {
                                            Vector3 playerPos = リズムパートで使用するプレイヤープロパティ.spotLightLightTrans.position;
                                            Vector3 lookDirection = position - playerPos;

                                            if (lookDirection.sqrMagnitude > 0.001f)
                                            {
                                                Quaternion targetRotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
                                                リズムパートで使用するプレイヤープロパティ.elbow.rotation = targetRotation;
                                            }
                                        })
                                        .AddTo(ref _disposableBag);
                                    })
                                    .AddTo(ref _disposableBag);
                                Sequence spotLightLightSeqence = null;
                                observableLightControllerDisposable = Observable.EveryUpdate()
                                    .Subscribe(_ =>
                                    {
                                        // クリックした際にライトを点灯させるがすぐ消す
                                        if (player.GetButtonDown("TapLight"))
                                        {
                                            リズムパートで使用するプレイヤープロパティ.spotLightLight.enabled = true;
                                            リズムパートで使用するプレイヤープロパティ.spotLightLight.intensity = 0f;
                                            if (spotLightLightSeqence != null &&
                                                spotLightLightSeqence.IsActive())
                                            {
                                                spotLightLightSeqence.Kill();
                                            }
                                            // 新しくシーケンスを作り直す
                                            spotLightLightSeqence = DOTween.Sequence()
                                                .Append(DOTween.To(
                                                    () => リズムパートで使用するプレイヤープロパティ.spotLightLight.intensity,
                                                    x => リズムパートで使用するプレイヤープロパティ.spotLightLight.intensity = x,
                                                    1f, 0.2f))
                                                .Append(DOTween.To(
                                                    () => リズムパートで使用するプレイヤープロパティ.spotLightLight.intensity,
                                                    x => リズムパートで使用するプレイヤープロパティ.spotLightLight.intensity = x,
                                                    0f, 0.2f))
                                                .OnComplete(() =>
                                                {
                                                    リズムパートで使用するプレイヤープロパティ.spotLightLight.enabled = false;
                                                });
                                            spotLightLightSeqence.Play();
                                            if (_playerViewModel.IsSelectedBattery)
                                            {
                                                // ViewModel経由で電池のTransformを取得
                                                var batteryTransform = _playerViewModel.BatteryTransform;
                                                if (batteryTransform != null)
                                                {
                                                    BatteryView batteryView = batteryTransform.GetComponent<BatteryView>();
                                                    batteryView.GetBattery();
                                                    _script_XyloApi.PlayBatteryGet3();
                                                }
                                            }
                                            if (_playerViewModel.BatteryTransform == null &&
                                                _playerViewModel.SelectedMissGhostAttackTransform != null)
                                            {
                                                _playerViewModel.SelectedMissGhostAttackTransform.gameObject.SetActive(false);
                                            }
                                        }
                                        // Xbox360コントローラー専用
                                        if (player.GetButtonDown("GetBattery"))
                                        {
                                            if (_playerViewModel.IsSelectedBattery)
                                            {
                                                // ViewModel経由で電池のTransformを取得
                                                var batteryTransform = _playerViewModel.BatteryTransform;
                                                if (batteryTransform != null)
                                                {
                                                    BatteryView batteryView = batteryTransform.GetComponent<BatteryView>();
                                                    batteryView.GetBattery();
                                                    _script_XyloApi.PlayBatteryGet3();
                                                }
                                            }
                                            if (_playerViewModel.BatteryTransform == null &&
                                                _playerViewModel.SelectedMissGhostAttackTransform != null)
                                            {
                                                _playerViewModel.SelectedMissGhostAttackTransform.gameObject.SetActive(false);
                                            }
                                        }
                                    })
                                    .AddTo(ref _disposableBag);
                                observableUpdateIsFailedDisposable = Observable.EveryUpdate()
                                    .Select(_ => _playerViewModel.IsFailed)
                                    .Where(x => x != null)
                                    .Take(1)
                                    .Subscribe(x =>
                                    {
                                        var customizeTable = set.playerCustomizeTable;
                                        var isNoHitPlayerForceMode = customizeTable.IsNoHitPlayerForceMode;
                                        observableIsFailedDisposable = x.Where(x => (_playerViewModel.EnemyBattlePart.Equals(EnemyBattlePart.Normal) &&
                                                !isNoHitPlayerForceMode) ||
                                            (_playerViewModel.EnemyBattlePart.Equals(EnemyBattlePart.Tutorial) &&
                                                _playerViewModel.BatteryDropType.CurrentValue.Equals(BatteryDropType.Falling)) &&
                                            x)
                                            .Subscribe(_ =>
                                            {
                                                // [Miss]失敗を購読した場合は電池を落とす
                                                if (_playerViewModel.BatteryTransform == null)
                                                {
                                                    Transform battery = DropBattery(headTrans, リズムパートで使用するプレイヤープロパティ.spotLightLightTrans);
                                                    _playerViewModel.SetBatteryTransform(battery);
                                                }
                                            })
                                            .AddTo(ref _disposableBag);
                                    })
                                    .AddTo(ref _disposableBag);
                            }
                            // リズム⇒探索：カメラをリセット
                            switch (part.Previous)
                            {
                                case InteractionPart.Rhythm:
                                    switch (part.Current)
                                    {
                                        case InteractionPart.Search:
                                            // ここだけクリア状態を直接参照しないと修正が困難なため
                                            if (_playerViewModel.IsMissionClear)
                                            {
                                                // クリアなら後続処理は中断
                                                return;
                                            }

                                            var localPosition = originHeadTransLocalPosition;
                                            headTrans.localPosition = localPosition;
                                            if (followPlayerCameraView != null)
                                                followPlayerCameraView.ResetFollowAndLookAt();
                                            // Rewairedで操作を禁止にする。着地したら暗幕フェードの透明度を元に戻す。
                                            player.controllers.maps.SetMapsEnabled(false, "Default");
                                            if (isGrounded.Value)
                                            {
                                                Observable.Create<bool>(observer =>
                                                {
                                                    if (fadeImageView.Value != null &&
                                                        selectsFadeImageView.Value == null)
                                                    {
                                                        StartCoroutine(fadeImageView.Value.PlayFadeOutDirection(observer, default, false));
                                                    }
                                                    else
                                                    {
                                                        StartCoroutine(selectsFadeImageView.Value.PlayFadeOutDirection(observer, default, false));
                                                    }
                                                    return Disposable.Empty;
                                                })
                                                    .Take(1)
                                                    .Subscribe(_ =>
                                                    {
                                                        _playerViewModel.SetIsPostRhythmFaceOff(true);
                                                    })
                                                    .AddTo(ref _disposableBag);
                                                player.controllers.maps.SetMapsEnabled(true, "Default");
                                            }
                                            else
                                            {
                                                isGrounded.DistinctUntilChanged()
                                                    .Where(x => x)
                                                    .Subscribe(_ =>
                                                    {
                                                        Observable.Create<bool>(observer =>
                                                        {
                                                            if (fadeImageView.Value != null &&
                                                                selectsFadeImageView.Value == null)
                                                            {
                                                                StartCoroutine(fadeImageView.Value.PlayFadeOutDirection(observer, default, false));
                                                            }
                                                            else
                                                            {
                                                                StartCoroutine(selectsFadeImageView.Value.PlayFadeOutDirection(observer, default, false));
                                                            }
                                                            return Disposable.Empty;
                                                        })
                                                            .Take(1)
                                                            .Subscribe(_ =>
                                                            {
                                                                _playerViewModel.SetIsPostRhythmFaceOff(true);
                                                            })
                                                            .AddTo(ref _disposableBag);
                                                        player.controllers.maps.SetMapsEnabled(true, "Default");
                                                    })
                                                    .AddTo(ref _disposableBag);
                                            }
                                            // 元の位置へ移動させる処理
                                            characterController.enabled = false;
                                            if (successShoutPosition.HasValue &&
                                                successShoutEulerAngles.HasValue)
                                            {
                                                trans.position = successShoutPosition.Value;
                                                trans.eulerAngles = successShoutEulerAngles.Value;
                                                _currentYaw = trans.eulerAngles.y;
                                            }
                                            // 初期値へリセット
                                            successShoutPosition = null;
                                            successShoutEulerAngles = null;
                                            characterController.enabled = true;

                                            break;
                                    }

                                    break;
                            }
                        })
                        .AddTo(ref _disposableBag);
                    // クリア時には購読停止
                    _playerViewModel.IsMissionClearReactive.Where(x => x)
                        .Take(1)
                        .Subscribe(_ =>
                        {
                            interactionPartDisposable?.Dispose();
                            observablePlayerControllerDisposable?.Dispose();
                        })
                        .AddTo(ref _disposableBag);
                    // 自力でExecute
                    x.Value = InteractionPart.None;
                    x.Value = InteractionPart.Search;
                })
                .AddTo(ref _disposableBag);
            // オバケが隠れている位置に接近した時に振動
            VibrationView vibrationView = GetComponent<VibrationView>();
            Observable.EveryUpdate()
                .Select(_ => _playerViewModel.OnActionPoltergeistPosition)
                .Where(x => x != null)
                .Take(1)
                .Subscribe(x =>
                {
                    x.Subscribe(x =>
                    {
                        // プレイヤーの現在位置を取得
                        Vector3 playerPosition = trans.position;
                        // 距離を計算
                        float distance = Vector3.Distance(playerPosition, x);
                        vibrationView.VibrateController(player, distance);
                    })
                    .AddTo(ref _disposableBag);
                })
                .AddTo(ref _disposableBag);
            Observable.EveryUpdate()
                .Select(_ => FindAnyObjectByType<FadeImageView>())
                .Where(x => x != null)
                .Take(1)
                .Subscribe(x =>
                {
                    fadeImageView.Value = x;
                })
                .AddTo(ref _disposableBag);
            Observable.EveryUpdate()
                .Select(_ => FindAnyObjectByType<Selects.Views.FadeImageView>())
                .Where(x => x != null)
                .Take(1)
                .Subscribe(x =>
                {
                    selectsFadeImageView.Value = x;
                })
                .AddTo(ref _disposableBag);
            // シャウトチャンスレンジ検知
            List<Transform> shoutChanceRanges = new List<Transform>();
            System.IDisposable disposableShoutChanceRangesSetter = null;
            // シャウト成功となる条件設定処理の実装
            // シャウトチャンスパート
            // + コライダー内
            // + マイク音量 or キーボード長押し⇒解放 or コントローラー長押し⇒解放
            ReactiveProperty<float> dbLevel = new ReactiveProperty<float>();
            System.IDisposable disposableDbLevel = null;
            // シャウト成功判定が既に実行されたかどうかを追跡
            bool isShoutSuccessProcessed = false;
            var playerTable = set.playerTable;
            _rayLength = playerTable.rayLengthDefault;
            var shoutSuccessStrategyId = playerShoutChanceTable.shoutSuccessStrategyId;
            // シャウト成功したか
            ReactiveCommand<bool> isSucceededShout = new ReactiveCommand<bool>();
            Observable.EveryUpdate()
                .Select(_ => _playerViewModel.InteractionPart)
                .Where(x => x != null)
                .Take(1)
                .Subscribe(x =>
                {
                    var tmpShoutSuccessStrategyId = shoutSuccessStrategyId;
                    x.Subscribe(x =>
                    {
                        var shoutSuccessStrategyId = tmpShoutSuccessStrategyId;
                        disposableShoutChanceRangesSetter?.Dispose();
                        disposableDbLevel?.Dispose();
                        // パートが変わったら成功判定フラグをリセット
                        isShoutSuccessProcessed = false;
                        switch (x)
                        {
                            case InteractionPart.ShoutChance:
                                disposableShoutChanceRangesSetter = Observable.EveryUpdate()
                                    .Subscribe(_ =>
                                    {
                                        shoutChanceRanges.Clear();
                                        float rayLength = _rayLength; // 正面に飛ばす長さ（必要に応じて調整）

                                        Vector3 origin = headTrans.position; // 目線の高さ
                                        Vector3 direction = headTrans.forward;
                                        
                                        // デバッグ：Sceneビューに赤線を描画
                                        Debug.DrawRay(origin, direction * rayLength, Color.red);

                                        RaycastHit[] hits = Physics.RaycastAll(origin, direction, rayLength);
                                        foreach (RaycastHit hit in hits)
                                        {
                                            if (hit.collider != null && hit.collider.name.StartsWith("ShoutChanceRange"))
                                            {
                                                Transform t = hit.collider.transform;
                                                if (!shoutChanceRanges.Contains(t))
                                                {
                                                    // シャウトチャンスの範囲の親オブジェクトである静的コライダー群から家具が持つコンポーネントを取得
                                                    var shoutChanceRangeView = t.GetComponent<ShoutChanceRangeView>();
                                                    if (shoutChanceRangeView.UseStatus.Equals(UseStatus.Using))
                                                    {
                                                        shoutChanceRanges.Add(t);
                                                    }
                                                }
                                            }
                                        }
                                    })
                                    .AddTo(ref _disposableBag);

                                // 毎フレーム条件をチェックする方式に変更（タイミングずれ問題を解決）
                                disposableDbLevel = Observable.EveryUpdate()
                                    .Where(_ => !isShoutSuccessProcessed)
                                    .Where(_ => シャウトチャンスパートの共通パラメータ管理用テーブル.シャウト達成デシベル <= dbLevel.Value &&
                                        0 < shoutChanceRanges.Count)
                                    .Take(1)
                                    .Subscribe(_ =>
                                    {
                                        var tmpShoutSuccessStrategyId = shoutSuccessStrategyId;
                                        isShoutSuccessProcessed = true;
                                        successShoutPosition = trans.position;
                                        successShoutEulerAngles = trans.eulerAngles;
                                        // [シャウト成功インタラクション] 1. シャウトチャンスレンジの中でオバケが潜んでいる家具かつ、一番近いコライダーからポルターガイストビューを取得
                                        poltergeistView = shoutChanceRanges
                                            .OrderBy(t => Vector3.SqrMagnitude(t.position - headTrans.position))
                                            .Select(q => q.GetComponent<ShoutChanceRangeView>().PoltergeistView)
                                            .FirstOrDefault();

                                        switch (tmpShoutSuccessStrategyId)
                                        {
                                            case 1:
                                                // [シャウト成功インタラクション] 1-a. シャウト成功したかを有効にして、シャウト成功判定タイマーを停止する
                                                isSucceededShout.Execute(true);
                                                _shoutSuccessedDisposable?.Dispose();

                                                break;
                                        }

                                        // [シャウト成功インタラクション] 2. オバケが飛び出すエフェクト生成
                                        poltergeistView.AsyncDoBurstGhosts();
                                        poltergeistView.InstanceMissileTempoSpawner();
                                        // BGM再生はトランザクション開始処理の中で実施
                                        poltergeistView.BeginTransactionGhostInStaticObjectStruct();
                                        _playerViewModel.SetInteractionPart(InteractionPart.Rhythm);
                                    })
                                    .AddTo(ref _disposableBag);

                                break;
                        }
                    })
                    .AddTo(ref _disposableBag);
                })
                .AddTo(ref _disposableBag);

            // 拾ったRegionSwitchTriggerの親要素からRegionを取得する。カメラにあるリスナーにてRegion情報を更新する。
            var tmpHitTriggerListener = hitTriggerListener;
            // カメラのリスナー情報
            ReactiveProperty<CriAtomListener> criAtomListener = new ReactiveProperty<CriAtomListener>();
            tmpHitTriggerListener.OnTriggerStayAsObservable()
                .Where(x => (regionSwitchTrigger.value & (1 << x.gameObject.layer)) != 0)
                .DistinctUntilChanged()
                .Subscribe(collider =>
                {
                    Camera mainCamera = Camera.main;
                    if (mainCamera == null)
                        return;

                    if (criAtomListener.CurrentValue == null)
                        criAtomListener.Value = mainCamera.GetComponent<CriAtomListener>();

                    var tmpCriAtomListener = criAtomListener.CurrentValue;
                    var trans = collider.transform;
                    var criAtomRegion = trans.GetComponentInParent<CriAtomRegion>();
                    // カメラのリスナーにてRegionが未設定または、異なる場合は更新する
                    if (tmpCriAtomListener.region3d == null || criAtomRegion != tmpCriAtomListener.region3d)
                    {
                        tmpCriAtomListener = UpdateCurrentRegion(criAtomRegion, tmpCriAtomListener);

                        criAtomListener.Value = tmpCriAtomListener;
                    }
                })
                .AddTo(ref _disposableBag);


            // シャウト成功／失敗によって、正気度の回復／消失を制御
            var shoutSuccessTimeSec = playerShoutChanceTable.シャウト成功判定タイマー;
            var shoutUpHorrorCount = playerShoutChanceTable.シャウト回復値;
            var shoutDownHorrorCount = playerShoutChanceTable.シャウト消失値;

            // ブレイブシャウト用
            // 一定のレベルを超えた際に一定時間減少を止める
            dbLevel.Where(x => (_playerViewModel.InteractionPart.CurrentValue.Equals(InteractionPart.Search) || _playerViewModel.InteractionPart.CurrentValue.Equals(InteractionPart.ShoutChance)) &&
                シャウトチャンスパートの共通パラメータ管理用テーブル.シャウト達成デシベル <= x &&
                !isStopHorrorCount)
                .Subscribe(async _ =>
                {
                    isStopHorrorCount = true;
                    _playerViewModel.SetIsStopHorrorCount(isStopHorrorCount);
                    int time = (int)(シャウトチャンスパートの共通パラメータ管理用テーブル.恐怖値のカウント停止時間 * 1000f);

                    switch (shoutSuccessStrategyId)
                    {
                        case 1:
                            _shoutSuccessedDisposable?.Dispose();
                            _shoutSuccessedDisposable = isSucceededShout.Take(1).Subscribe(isSucceededShout =>
                            {
                                if (isSucceededShout)
                                {
                                    // 恐怖値が減少（≒正気度を回復）
                                    _playerViewModel.AddHorrorCount(shoutUpHorrorCount * -1f);

                                    // 実績「④かくれんぼ、サイキョー！（連続5回、シャウトでおばけを見つけた）」を解除
                                    SteamAchievementManager.Instance?.AddHideAndSeekSuccess();

                                    // 実績「⑩青いおばけもビックリ！（ステージに入ってN秒以内におばけを驚かせたorN秒以内にステージクリア）」を解除
                                    SteamAchievementManager.Instance?.CheckQuickGhostDiscovery();
                                }
                                else
                                {
                                    // 恐怖値が増加（≒正気度を消失）
                                    _playerViewModel.AddHorrorCount(shoutDownHorrorCount * 1f);

                                    // 実績「④かくれんぼ、サイキョー！（連続5回、シャウトでおばけを見つけた）」を解除（※カウントリセット）
                                    SteamAchievementManager.Instance?.ResetHideAndSeekStreak();
                                }

                            })
                                .AddTo(ref _disposableBag);

                            break;
                    }

                    await Task.Delay(time);

                    isStopHorrorCount = false;
                    _playerViewModel.SetIsStopHorrorCount(isStopHorrorCount);
                    switch (shoutSuccessStrategyId)
                    {
                        case 1:
                            isSucceededShout.Execute(false);

                            break;
                    }
                })
                .AddTo(ref _disposableBag);

            // シャウト成功の場合、一定時間恐怖値の減少を止める_実績用
            ReactiveProperty<bool> isStopHorrorCountSteamAchievementManager = new ReactiveProperty<bool>();

            // 実績解除用にシャウト入力を監視（③）
            dbLevel.Where(x => (_playerViewModel.InteractionPart.CurrentValue.Equals(InteractionPart.Search) || _playerViewModel.InteractionPart.CurrentValue.Equals(InteractionPart.ShoutChance)) &&
                シャウトチャンスパートの共通パラメータ管理用テーブル.シャウト達成デシベル <= x &&
                !isStopHorrorCountSteamAchievementManager.Value)
                .Subscribe(async _ =>
                {
                    isStopHorrorCountSteamAchievementManager.Value = true;

                    int time = (int)(シャウトチャンスパートの共通パラメータ管理用テーブル.恐怖値のカウント停止時間_実績用 * 1000f);

                    // 実績「③シャウト！シャウト！シャウト！（シャウト回数が50回に到達したとき）」を解除
                    SteamAchievementManager.Instance?.AddShoutCount();

                    await Task.Delay(time);

                    isStopHorrorCountSteamAchievementManager.Value = false;
                })
                .AddTo(ref _disposableBag);

            // 実績解除用にシャウト入力を監視（⑦）
            dbLevel.Where(x => (_playerViewModel.InteractionPart.CurrentValue.Equals(InteractionPart.Search) || _playerViewModel.InteractionPart.CurrentValue.Equals(InteractionPart.ShoutChance)) &&
                シャウトチャンスパートの共通パラメータ管理用テーブル.シャウト達成デシベル_実績用 < x)
                .Take(1)
                .Subscribe(dbLevel =>
                {
                    var shoutValue = dbLevel;
                    var maxValue = シャウトチャンスパートの共通パラメータ管理用テーブル.シャウト達成デシベル_実績用;

                    // 実績「⑦ぎゃ〜〜〜！（最大値を越えるシャウトを行った）」を解除
                    SteamAchievementManager.Instance?.CheckShoutMaxOver(shoutValue, maxValue);
                })
                .AddTo(ref _disposableBag);

            Observable.EveryUpdate()
                .Where(_ => characterController.enabled)
                .Subscribe(_ =>
                {
                    InputMic(player, dbLevel);
                })
                .AddTo(ref _disposableBag);
            ReactiveProperty<float> dbLevelShoutNote = new ReactiveProperty<float>();
            Observable.EveryUpdate()
                .Where(_ => _playerViewModel.ShoutNoteActive)
                .Subscribe(_ =>
                {
                    InputMicButtonOnly(player, dbLevelShoutNote);
                })
                .AddTo(ref _disposableBag);
            // ライトは一旦、消す
            リズムパートで使用するプレイヤープロパティ.spotLightLight.enabled = false;
            // プレイヤーの体力初期設定
            Observable.EveryUpdate()
                .Select(_ => GameManager.Instance)
                .Where(x => x != null)
                .Take(1)
                .Subscribe(manager =>
                {
                    Observable.EveryUpdate()
                        .Select(_ => manager.LevelOwner.PlayerHealthPointMax)
                        .Where(x => x != null)
                        .Take(1)
                        .Subscribe(hpMax =>
                        {
                            _playerViewModel.SetHealthPointMax(hpMax.Value);
                        })
                        .AddTo(ref _disposableBag);
                })
                .AddTo(ref _disposableBag);
            // 当たり判定用のトリガーは常にカメラを追従する
            var hitTriggerTrans = リズムパートで使用するプレイヤープロパティ.hitTrigger.transform;
            Observable.EveryUpdate()
                .Select(_ => followPlayerCameraView)
                .Where(x => x != null)
                .Subscribe(followPlayerCameraView =>
                {
                    hitTriggerTrans.position = followPlayerCameraView.transform.position;
                })
                .AddTo(ref _disposableBag);
            // 追加SE再生のためシャウトチャンスレンジ検知
            Observable.EveryUpdate()
                .Subscribe(_ =>
                {
                    float rayLength = _rayLength;

                    Vector3 origin = headTrans.position;
                    Vector3 direction = headTrans.forward;

                    Debug.DrawRay(origin, direction * rayLength, Color.red);

                    // ヒット結果をクリアして今フレームのヒット集合を構築
                    _currentHitSetToPoltergeistAddSePlayer.Clear();
                    int hitCount = Physics.RaycastNonAlloc(origin, direction, _hitBufferToPoltergeistAddSePlayer, rayLength);
                    for (int i = 0; i < hitCount; i++)
                    {
                        var hit = _hitBufferToPoltergeistAddSePlayer[i];
                        if (hit.collider == null ||
                            !hit.collider.name.StartsWith("ShoutChanceRange"))
                            continue;

                        Transform t = hit.collider.transform;
                        if (!_currentHitSetToPoltergeistAddSePlayer.Add(t))
                            // 同一フレームで既に処理済み
                            continue;

                        if (_shoutChanceRangesToPoltergeistAddSePlayer.Contains(t))
                            // 一度再生した場合、レイ情報が変わらない限り連続再生はしない
                            continue;

                        // シャウトチャンスの範囲の親オブジェクトである静的コライダー群から家具が持つコンポーネントを取得
                        var shoutChanceRangeView = t.GetComponent<ShoutChanceRangeView>();
                        if (shoutChanceRangeView == null)
                            continue;

                        var poltergeistView = shoutChanceRangeView.PoltergeistView;
                        if (poltergeistView == null)
                            continue;

                        poltergeistView.DoPlayAddSEOnce();
                        _shoutChanceRangesToPoltergeistAddSePlayer.Add(t);
                    }

                    // 今フレームのヒット対象に該当しない要素をリストから削除
                    // 後方からのRemoveAtでインデックスずれを回避
                    for (int i = _shoutChanceRangesToPoltergeistAddSePlayer.Count - 1; i >= 0; i--)
                    {
                        Transform t = _shoutChanceRangesToPoltergeistAddSePlayer[i];
                        // 破棄済み(Unityのnull)またはヒット対象外なら削除
                        if (t == null || !_currentHitSetToPoltergeistAddSePlayer.Contains(t))
                        {
                            _shoutChanceRangesToPoltergeistAddSePlayer.RemoveAt(i);
                        }
                    }
                })
                .AddTo(ref _disposableBag);
            _playerViewModel.SetPlayerHead(headTrans);
            _playerViewModel.SetPlayerCharacterController(characterController);
            _didStartAsObservable.OnNext(Unit.Default);
            _didStartAsObservable.OnCompleted();
        }

        /// <summary>
        /// カメラのリスナーにてRegionを更新
        /// </summary>
        /// <param name="criAtomRegion">CRIのリージョン</param>
        /// <param name="criAtomListener">カメラのリスナー</param>
        /// <returns>カメラのリスナー</returns>
        private CriAtomListener UpdateCurrentRegion(CriAtomRegion criAtomRegion, CriAtomListener criAtomListener)
        {
            var tmpCriAtomListener = criAtomListener;

            tmpCriAtomListener.region3d = criAtomRegion;

            return tmpCriAtomListener;
        }

        /// <summary>
        /// マイク入力を反映
        /// </summary>
        /// <param name="player">Rewired</param>
        /// <param name="dbLevel">デシベルレベル</param>
        private void InputMic(Player player, ReactiveProperty<float> dbLevel)
        {
            bool inhaleHeld = player.GetButtonDown("Inhale");
            bool inhaleHeldCon = (player.GetButtonDown("InhaleHalfLeft") && player.GetButton("InhaleHalfRight")) ||
                (player.GetButton("InhaleHalfLeft") && player.GetButtonDown("InhaleHalfRight"));
            bool isMicInput = _script_XyloApi.IsMicInput();

            // Inhale 単体の入力
            if (inhaleHeld &&
                !inhaleHeldCon &&
                !isMicInput)
            {
                if (!_isInhaling)
                {
                    _isInhaling = true;
                    // キー／トリガー入力のためそれっぽいMAX値をセット
                    dbLevel.Value = シャウトチャンスパートの共通パラメータ管理用テーブル.シャウトゲージスライダー最大値;
                }
            }
            else
            {
                if (_isInhaling)
                {
                    _isInhaling = false;
                }
            }

            // 両方のHalfInhaleを長押し
            if (inhaleHeldCon &&
                !inhaleHeld &&
                !isMicInput)
            {
                if (!_isDualInhaling)
                {
                    _isDualInhaling = true;
                    // キー／トリガー入力のためそれっぽいMAX値をセット
                    dbLevel.Value = シャウトチャンスパートの共通パラメータ管理用テーブル.シャウトゲージスライダー最大値;
                }
            }
            else
            {
                if (_isDualInhaling)
                {
                    _isDualInhaling = false;
                }
            }

            // マイク入力の取得
            if (!inhaleHeld &&
                !inhaleHeldCon &&
                isMicInput)
            {
                dbLevel.Value = _script_XyloApi.GetDBLevel();
            }

            _playerViewModel.SetDbLevel(dbLevel.Value);
            // どちらも押されていない場合も毎フレーム 0 に戻す（押し直しに備える）
            if (!inhaleHeld && !inhaleHeldCon &&
                !isMicInput)
            {
                if (!_isInhaling && !_isDualInhaling)
                {
                    dbLevel.Value = 0f;
                }
            }
        }

        /// <summary>
        /// マイク入力を反映
        /// </summary>
        /// <param name="player">Rewired</param>
        /// <param name="dbLevelShoutNote">デシベルレベル（シャウトノーツ用）</param>
        /// <remarks>ボタン入力のみ</remarks>
        private void InputMicButtonOnly(Player player, ReactiveProperty<float> dbLevelShoutNote)
        {
            var table = シャウトチャンスパートの共通パラメータ管理用テーブル;
            float releaseTimeSec = table.マイク手動入力解放時間;

            bool inhaleHeld = player.GetButtonDown("Inhale");
            bool inhaleHeldCon = (player.GetButtonDown("InhaleHalfLeft") && player.GetButton("InhaleHalfRight")) ||
                (player.GetButton("InhaleHalfLeft") && player.GetButtonDown("InhaleHalfRight"));
            bool isMicInput = _script_XyloApi.IsMicInput();
            bool isMicActive = table.IsMicButtonActive(player);

            if (!isMicActive)
            {
                _shoutNoteMicTimer = 0f;
                dbLevelShoutNote.Value = 0f;

                return;
            }

            // Inhale 単体の入力 (長押しには対応させないのでGetButtonDownの時のみ判定)
            if (inhaleHeld &&
                !inhaleHeldCon &&
                !isMicInput)
            {
                // タイマーの延長（セット）
                _shoutNoteMicTimer = releaseTimeSec;
            }

            // 両方のHalfInhaleの入力 (長押しには対応させない)
            if (inhaleHeldCon &&
                !inhaleHeld &&
                !isMicInput)
            {
                // タイマーの延長（セット）
                _shoutNoteMicTimer = releaseTimeSec;
            }

            // タイマーが有効な場合は入力値として渡す
            if (_shoutNoteMicTimer > 0f)
            {
                _shoutNoteMicTimer -= Time.deltaTime;
                dbLevelShoutNote.Value = table.マイク手動入力値;

                if (_shoutNoteMicTimer <= 0f)
                {
                    dbLevelShoutNote.Value = 0f;
                    // マイク入力の平均もリセット
                    _script_XyloApi.DoClearVolumeHistory();
                }
            }

            if (0f < dbLevelShoutNote.Value)
            {
                _script_XyloApi.SetMicButtonInput(dbLevelShoutNote.Value);
            }
        }

        private void OnDestroy()
        {
            var set = settings;
            var playerShoutChanceTable = シャウトチャンスパートの共通パラメータ管理用テーブル;
            _disposableBag.Dispose();
            _script_XyloApi?.Dispose();
            _playerViewModel?.Dispose();

            set.startDirectionSequencer.Dispose();
            var customizeTable = set.playerCustomizeTable;
            customizeTable.Dispose();

            _currentHitSetToPoltergeistAddSePlayer.Clear();
            _shoutChanceRangesToPoltergeistAddSePlayer.Clear();

            var shoutSuccessStrategyId = playerShoutChanceTable.shoutSuccessStrategyId;

            switch (shoutSuccessStrategyId)
            {
                case 1:
                    _shoutSuccessedDisposable?.Dispose();

                    break;
            }
        }

        /// <summary>
        /// プレイヤー制御
        /// </summary>
        /// <param name="enabled">有効／無効</param>
        /// <param name="characterController">キャラクターコントローラー</param>
        /// <param name="playerEnabled">Rewiredプレイヤーの有効／無効</param>
        /// <param name="player">Rewiredプレイヤー</param>
        private void SetPlayerController(bool enabled, CharacterController characterController, int playerEnabled, Player player)
        {
            characterController.enabled = enabled;
            switch (playerEnabled)
            {
                case 1:
                    player.controllers.maps.SetMapsEnabled(false, "Default");

                    break;
                case 2:
                    player.controllers.maps.SetMapsEnabled(true, "Default");

                    break;
            }
        }

        public Observable<Unit> DidStartAsObservable()
        {
            return Observable.Create<Unit>(observer =>
            {
                _didStartAsObservable.Take(1)
                    .Subscribe(_ =>
                    {
                        observer.OnNext(Unit.Default);
                        observer.OnCompleted();
                    })
                    .AddTo(ref _disposableBag);

                return Disposable.Empty;
            });
        }

        /// <summary>
        /// 現在のY軸回転角度 (左右回転)をセット
        /// </summary>
        /// <param name="currentYaw">現在のY軸回転角度 (左右回転)</param>
        public void SetCurrentYaw(float currentYaw)
        {
            _currentYaw = currentYaw;
        }

        /// <summary>
        /// プレイヤーのシャウト判定用レイの距離を切り替える
        /// </summary>
        /// <param name="type">距離タイプ</param>
        /// <remarks>距離パラメータの直接指定は禁止<br/>
        /// 距離タイプで分けて、数値に応じてテーブルに設定された距離へ更新する<br/>
        /// 設定はロジック上で追加する</remarks>
        public void SwitchRayLengthType(int type = 0)
        {
            float rayLength = 0f;
            var set = settings;
            var playerTable = set.playerTable;

            switch (type)
            {
                case 0:
                    rayLength = playerTable.rayLengthDefault;

                    break;
                case 1:
                    rayLength = playerTable.rayLengthTutorialShoutPractice;

                    break;
                case 2:
                    rayLength = playerTable.rayLengthTutorialShoutPerformance;

                    break;
            }

            _rayLength = rayLength;
        }

        /// <summary>
        /// ポルターガイストの方へ向きを調整
        /// </summary>
        /// <param name="observer">オブザーバー</param>
        /// <param name="trans">トランスフォーム</param>
        /// <param name="poltergeistTransform">ポルターガイストのトランスフォーム</param>
        /// <param name="duration">終了時間</param>
        /// <returns>コルーチン</returns>
        private IEnumerator LookAtLoopPoltergeist(Observer<bool> observer, Transform trans, Transform poltergeistTransform, float duration)
        {
            float elapsedTimeSec = 0f;
            while (elapsedTimeSec < duration)
            {
                elapsedTimeSec += Time.deltaTime;
                trans.LookAt(poltergeistTransform);

                yield return null;
            }
            observer.OnNext(true);
            observer.OnCompleted();

            yield return null;
        }

        /// <summary>
        /// 頭の角度XYを調整
        /// </summary>
        /// <param name="targetGhost">視界ジャック用ゴースト</param>
        /// <param name="headTrans">カメラ視線用のトランスフォーム</param>
        /// <param name="player">Rewiredのプレイヤー</param>
        /// <param name="currentYaw">視点</param>
        /// <param name="currentPitch">ピッチ</param>
        /// <param name="aimSensitivity">視点速度補正</param>
        private void AjustHeadEulerAnglesXY(Transform targetGhost, Transform headTrans, Player player, ref float currentYaw, ref float currentPitch, float aimSensitivity)
        {
            if (targetGhost != null)
            {
                Vector3 lookDir = targetGhost.position - headTrans.position;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    Quaternion lookRotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                    var euler = lookRotation.eulerAngles;
                    currentPitch = euler.x;
                    currentYaw = euler.y;
                }
            }
            else
            {
                float aimX = player.GetAxis("AimMoveHorizontal");
                float aimY = player.GetAxis("AimMoveVertical");
                // 視点変更 (角度を直接加算)
                currentYaw += aimX * aimSensitivity * Time.deltaTime;
                currentPitch -= aimY * aimSensitivity * Time.deltaTime;

                // ピッチ角度を制限 (-90度～90度)
                currentPitch = Mathf.DeltaAngle(0, currentPitch); // 340度なら-20度に変換される
                currentPitch = Mathf.Clamp(currentPitch, -90f, 90f);
            }
        }

        /// <summary>
        /// 電池を落とす
        /// </summary>
        /// <param name="headTrans">カメラ視線用のトランスフォーム</param>
        /// <param name="spotLightLightTrans">スポットライトのトランスフォーム</param>
        /// <returns>バッテリーのトランスフォーム</returns>
        private Transform DropBattery(Transform headTrans, Transform spotLightLightTrans)
        {
            if (リズムパートで使用するプレイヤープロパティ.batteryPrefab == null)
            {
                Debug.LogWarning("BatteryPrefab が設定されていません。");
                return null;
            }

            // プレイヤーの正面方向
            Vector3 forward = headTrans.forward;

            // プレイヤーの向き（Y軸）に基づく角度にランダム±20度を加える
            float baseYaw = headTrans.rotation.eulerAngles.y;
            float randomOffset = Random.Range(-20f, 20f);
            float finalYaw = baseYaw + randomOffset;

            Quaternion rotation = Quaternion.Euler(0, finalYaw, 0);
            Vector3 offsetDirection = rotation * Vector3.forward;

            Vector3 spawnPosition = headTrans.position + offsetDirection.normalized * 1f + Vector3.down * 0.2f;

            // 電池を生成
            Transform battery = Instantiate(リズムパートで使用するプレイヤープロパティ.batteryPrefab, spotLightLightTrans.position, Quaternion.identity);
            BatteryView batteryView = battery.GetComponent<BatteryView>();
            // 回転と移動を組み合わせたシーケンスを作成
            Sequence batterySeq = DOTween.Sequence();
            // ターゲットの向き（移動方向を向く）
            Vector3 direction = spawnPosition - spotLightLightTrans.position;
            // 移動しながら回転（0.5秒程度で調整）
            batterySeq
                .Append(battery.DOMove(spawnPosition, 0.5f).SetEase(Ease.OutQuad))
                .Join(battery.DORotate(new Vector3(360f, 0f, 0f), 0.5f, RotateMode.FastBeyond360).SetEase(Ease.OutQuad))
                .OnComplete(() =>
                {
                    Vector3 direction = spawnPosition - battery.position;
                    if (direction.sqrMagnitude > 0.001f)
                    {
                        battery.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                    }
                    _script_XyloApi.PlayBatteryLost1();
                    batteryView.SetEnabledCollider(true);
                })
                .Play();

            return battery;
        }

        /// <summary>
        /// オバケの引っ越し
        /// </summary>
        /// <param name="ghostTeamID">オバケ団体ID</param>
        private void DoShuffleNewStaticObject(string ghostTeamID)
        {
            var poltergeistView = SearchPoltergeistView(ghostTeamID);
            poltergeistView.ShuffleNewStaticObject();
        }

        /// <summary>
        /// 拠点を空室にする
        /// </summary>
        /// <param name="ghostTeamID">オバケ団体ID</param>
        private void DoExitGhost(string ghostTeamID)
        {
            var poltergeistView = SearchPoltergeistView(ghostTeamID);
            poltergeistView.ExitGhost();
        }

        /// <summary>
        /// ポルターガイストのビューを検索
        /// </summary>
        /// <param name="ghostTeamID">オバケ団体ID</param>
        /// <returns>ポルターガイストのビュー</returns>
        private PoltergeistView SearchPoltergeistView(string ghostTeamID)
        {
            // ghostTeamIDからの逆引きでViewのIDを取得
            int targetPoltergeistViewID = 0;
            var ghostInStaticObjectStructs = _playerViewModel.GhostInStaticObjectStructs;
            if (ghostInStaticObjectStructs != null &&
                0 < ghostInStaticObjectStructs.Count)
            {
                var ghostInStaticObjectStruct = ghostInStaticObjectStructs.FirstOrDefault(q => q.ghostTeamID != null &&
                        q.ghostTeamID.Value.Equals(ghostTeamID));
                targetPoltergeistViewID = ghostInStaticObjectStruct.poltergeistViewID;
            }
            // 対象のポルターガイストを取得 
            var poltergeistViews = FindObjectsByType<PoltergeistView>(FindObjectsSortMode.None);
            // ViewのIDとpoltergeistViewsのGetInstanceIdを検索
            var poltergeistView = poltergeistViews.FirstOrDefault(q => q.GhostInStaticObjectStruct.poltergeistViewID == targetPoltergeistViewID);
            return poltergeistView;
        }

        /// <summary>
        /// 指定位置まで移動
        /// </summary>
        /// <param name="startPointTrans">ステージ開始位置</param>
        /// <param name="isCompletedStartDirection">ステージ開始演出が完了したか</param>
        /// <param name="trans">トランスフォーム</param>
        /// <param name="headTrans">カメラ視線用のトランスフォーム</param>
        /// <param name="characterController">キャラクター移動制御</param>
        /// <param name="currentYaw">現在のY軸回転角度 (左右回転)</param>
        /// <param name="startDirectionSequencer">ステージ開始演出のシーケンサ</param>
        /// <param name="token">キャンセラレーショントークン</param>
        private void MoveToPoint(Transform startPointTrans, bool isCompletedStartDirection, Transform trans, Transform headTrans, CharacterController characterController,
            ref float currentYaw, StartDirectionSequencer startDirectionSequencer, CancellationToken token)
        {
            var sequencer = startDirectionSequencer;
            sequencer.SetDoTeleportDelegate(
                (position, angles, playerTransform, playerHeadTransform, playerView) => TeleportPlayer(position, angles, playerTransform, playerHeadTransform, playerView),
                startPointTrans.position,
                startPointTrans.eulerAngles,
                trans,
                headTrans,
                this,
                token
            ).Forget();
        }

        /// <summary>
        /// プレイヤーを座標位置へ瞬間移動
        /// </summary>
        /// <param name="position">移動先の位置</param>
        /// <param name="angles">移動先の角度</param>
        /// <param name="playerTransform">プレイヤーのTransform</param>
        /// <param name="playerHeadTransform">プレイヤー頭のTransform</param>
        /// <param name="playerView">プレイヤーのビュー</param>
        private void TeleportPlayer(Vector3 position, Vector3 angles, Transform playerTransform, Transform playerHeadTransform, PlayerView playerView)
        {
            playerTransform.position = position;
            playerTransform.eulerAngles = angles;
            playerHeadTransform.eulerAngles = angles;
            playerView.SetCurrentYaw(angles.y);
        }
    }

    /// <summary>
    /// プレイヤーの設定
    /// </summary>
    [System.Serializable]
    public class PlayerSettrings
    {
        /// <summary>対象シーン名</summary>
        /// <remarks>セレクトシーンを指定する</remarks>
        public string targetSceneName;
        /// <summary>懐中電灯</summary>
        public Transform FlashLight;
        /// <summary>ステージ開始演出のシーケンサ</summary>
        public StartDirectionSequencer startDirectionSequencer;
        /// <summary>プレイヤーのテーブル</summary>
        public PlayerTable playerTable;
        /// <summary>プレイヤーのカスタマイズテーブル</summary>
        public PlayerCustomizeTable playerCustomizeTable;
    }
}
