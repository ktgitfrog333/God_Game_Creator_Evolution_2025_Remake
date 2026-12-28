using R3;
using UnityEngine;

namespace Mains.Views
{
    /// <summary>
    /// グルーヴのビュー
    /// </summary>
    [CreateAssetMenu(fileName = "Add_04_05_globeView", menuName = "Scriptable Objects/Add_04_05_globeView")]
    public class Add_04_05_globeView : ScriptableObject, System.IDisposable
    {
        /// <summary>演出の停止</summary>
        private ReactiveCommand<Unit> _onStoppedDirection;
        /// <summary>演出の停止</summary>
        public ReactiveCommand<Unit> OnStoppedDirection => _onStoppedDirection;
        /// <summary>初期化完了フラグ</summary>
        private bool _isCompletedInitialized;
        /// <summary>ウォールクロックポジションルートのステートマシンビヘイビア</summary>
        /// <remarks>グルーヴ用</remarks>
        private ReactiveProperty<AddWallClock_PositionRootSMBOnCompleted> _addWallClock_PositionRootSMB_04_05_globeOnCompleted;
        /// <summary>グルーヴのアニメータ</summary>
        private ReactiveProperty<Animator> _add_04_05_globeAnimator;
        /// <summary>R3のリソース管理</summary>
        private DisposableBag _disposableBag;

        public void Initialize(Animator add_04_05_globeAnimator)
        {
            if (_isCompletedInitialized) return;

            _onStoppedDirection = new ReactiveCommand<Unit>();
            _addWallClock_PositionRootSMB_04_05_globeOnCompleted = new ReactiveProperty<AddWallClock_PositionRootSMBOnCompleted>();
            _add_04_05_globeAnimator = new ReactiveProperty<Animator>();
            _disposableBag = new DisposableBag();

            var addWallClock_PositionRootSMB_04_05_globeOnCompleted = add_04_05_globeAnimator.GetBehaviour<AddWallClock_PositionRootSMBOnCompleted>();
            addWallClock_PositionRootSMB_04_05_globeOnCompleted.Initialize();
            addWallClock_PositionRootSMB_04_05_globeOnCompleted.OnAction.Subscribe(_ => _onStoppedDirection.Execute(Unit.Default)).AddTo(ref _disposableBag);

            _addWallClock_PositionRootSMB_04_05_globeOnCompleted.Value = addWallClock_PositionRootSMB_04_05_globeOnCompleted;
            _add_04_05_globeAnimator.Value = add_04_05_globeAnimator;
            _isCompletedInitialized = true;
        }

        /// <summary>
        /// 演出の再生
        /// </summary>
        public void PlayDirection()
        {
            var add_04_05_globeAnimator = _add_04_05_globeAnimator.Value;

            add_04_05_globeAnimator.SetTrigger("OnHit");
        }

        /// <summary>
        /// 演出の停止
        /// </summary>
        public void StopDirection()
        {
            var add_04_05_globeAnimator = _add_04_05_globeAnimator.Value;

            // 実行中のアニメーションを停止（トリガーもリセット）
            add_04_05_globeAnimator.ResetTrigger("OnHit");

            // 現在のステートを先頭から再生し直すことで、実行中の演出を中断する
            // ※レイヤー0の現在ステートを取得し、normalizedTimeを0にして再スタート
            var stateInfo_04_05_globe = add_04_05_globeAnimator.GetCurrentAnimatorStateInfo(0);

            add_04_05_globeAnimator.Play(stateInfo_04_05_globe.fullPathHash, 0, 1.0f);
            add_04_05_globeAnimator.Update(0f);
        }

        public void Dispose()
        {
            _disposableBag.Dispose();

            var addWallClock_PositionRootSMB_04_05_globeOnCompleted = _addWallClock_PositionRootSMB_04_05_globeOnCompleted.Value;

            addWallClock_PositionRootSMB_04_05_globeOnCompleted.Dispose();

            _onStoppedDirection = null;
            _addWallClock_PositionRootSMB_04_05_globeOnCompleted = null;
            _add_04_05_globeAnimator = null;
            _isCompletedInitialized = false;
        }
    }
}
