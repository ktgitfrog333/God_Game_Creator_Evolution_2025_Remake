using R3;
using UnityEngine;

namespace Mains.Views
{
    /// <summary>
    /// ウォールクロックポジションルートのビュー
    /// </summary>
    [CreateAssetMenu(fileName = "AddWallClock_PositionRootView", menuName = "Scriptable Objects/AddWallClock_PositionRootView")]
    public class AddWallClock_PositionRootView : ScriptableObject, System.IDisposable
    {
        /// <summary>演出の停止</summary>
        private ReactiveCommand<Unit> _onStoppedDirection;
        /// <summary>演出の停止</summary>
        public ReactiveCommand<Unit> OnStoppedDirection => _onStoppedDirection;
        /// <summary>初期化完了フラグ</summary>
        private bool _isCompletedInitialized;
        /// <summary>ウォールクロックポジションルートのステートマシンビヘイビア</summary>
        /// <remarks>ウォールクロック用</remarks>
        private ReactiveProperty<AddWallClock_PositionRootSMBOnCompleted> _addWallClock_PositionRootSMB_03_09_wall_clocOnCompleted;
        /// <summary>ウォールクロックポジションルートのステートマシンビヘイビア</summary>
        /// <remarks>ピジョン用</remarks>
        private ReactiveProperty<AddWallClock_PositionRootSMBOnCompleted> _addWallClock_PositionRootSMB_03_09_pigeonOnCompleted;
        /// <summary>ウォールクロックのアニメータ</summary>
        private ReactiveProperty<Animator> _add_03_09_wall_clockAnimator;
        /// <summary>ピジョンのアニメータ</summary>
        private ReactiveProperty<Animator> _add_03_09_pigeonAnimator;
        /// <summary>R3のリソース管理</summary>
        private DisposableBag _disposableBag;

        public void Initialize(Animator add_03_09_wall_clockAnimator, Animator add_03_09_pigeonAnimator)
        {
            if (_isCompletedInitialized) return;

            _onStoppedDirection = new ReactiveCommand<Unit>();
            _addWallClock_PositionRootSMB_03_09_wall_clocOnCompleted = new ReactiveProperty<AddWallClock_PositionRootSMBOnCompleted>();
            _add_03_09_wall_clockAnimator = new ReactiveProperty<Animator>();
            _addWallClock_PositionRootSMB_03_09_pigeonOnCompleted = new ReactiveProperty<AddWallClock_PositionRootSMBOnCompleted>();
            _add_03_09_pigeonAnimator = new ReactiveProperty<Animator>();
            _disposableBag = new DisposableBag();

            var addWallClock_PositionRootSMBOnCompleted = add_03_09_wall_clockAnimator.GetBehaviour<AddWallClock_PositionRootSMBOnCompleted>();
            addWallClock_PositionRootSMBOnCompleted.Initialize();
            addWallClock_PositionRootSMBOnCompleted.OnAction.Subscribe(_ => _onStoppedDirection.Execute(Unit.Default)).AddTo(ref _disposableBag);
            var addWallClock_PositionRootSMB_03_09_pigeonOnCompleted = add_03_09_pigeonAnimator.GetBehaviour<AddWallClock_PositionRootSMBOnCompleted>();
            addWallClock_PositionRootSMB_03_09_pigeonOnCompleted.Initialize();
            addWallClock_PositionRootSMB_03_09_pigeonOnCompleted.OnAction.Subscribe(_ => _onStoppedDirection.Execute(Unit.Default)).AddTo(ref _disposableBag);

            _addWallClock_PositionRootSMB_03_09_wall_clocOnCompleted.Value = addWallClock_PositionRootSMBOnCompleted;
            _add_03_09_wall_clockAnimator.Value = add_03_09_wall_clockAnimator;
            _addWallClock_PositionRootSMB_03_09_pigeonOnCompleted.Value = addWallClock_PositionRootSMB_03_09_pigeonOnCompleted;
            _add_03_09_pigeonAnimator.Value = add_03_09_pigeonAnimator;
            _isCompletedInitialized = true;
        }

        /// <summary>
        /// 演出の再生
        /// </summary>
        public void PlayDirection()
        {
            var add_03_09_wall_clockAnimator = _add_03_09_wall_clockAnimator.Value;
            var add_03_09_pigeonAnimator = _add_03_09_pigeonAnimator.Value;

            add_03_09_wall_clockAnimator.SetTrigger("OnHit");
            add_03_09_pigeonAnimator.SetTrigger("OnHit");
        }

        /// <summary>
        /// 演出の停止
        /// </summary>
        public void StopDirection()
        {
            var add_03_09_wall_clockAnimator = _add_03_09_wall_clockAnimator.Value;
            var add_03_09_pigeonAnimator = _add_03_09_pigeonAnimator.Value;

            // 実行中のアニメーションを停止（トリガーもリセット）
            add_03_09_wall_clockAnimator.ResetTrigger("OnHit");
            add_03_09_pigeonAnimator.ResetTrigger("OnHit");

            // 現在のステートを先頭から再生し直すことで、実行中の演出を中断する
            // ※レイヤー0の現在ステートを取得し、normalizedTimeを0にして再スタート
            var stateInfo_03_09_wall_clock = add_03_09_wall_clockAnimator.GetCurrentAnimatorStateInfo(0);
            var stateInfo_03_09_pigeon = add_03_09_pigeonAnimator.GetCurrentAnimatorStateInfo(0);

            add_03_09_wall_clockAnimator.Play(stateInfo_03_09_wall_clock.fullPathHash, 0, 1.0f);
            add_03_09_wall_clockAnimator.Update(0f);
            add_03_09_pigeonAnimator.Play(stateInfo_03_09_pigeon.fullPathHash, 0, 1.0f);
            add_03_09_pigeonAnimator.Update(0f);
        }

        public void Dispose()
        {
            _disposableBag.Dispose();

            var addWallClock_PositionRootSMBOnCompleted = _addWallClock_PositionRootSMB_03_09_wall_clocOnCompleted.Value;
            var addWallClock_PositionRootSMB_03_09_pigeonOnCompleted = _addWallClock_PositionRootSMB_03_09_pigeonOnCompleted.Value;

            addWallClock_PositionRootSMBOnCompleted.Dispose();
            addWallClock_PositionRootSMB_03_09_pigeonOnCompleted.Dispose();

            _onStoppedDirection = null;
            _addWallClock_PositionRootSMB_03_09_wall_clocOnCompleted = null;
            _addWallClock_PositionRootSMB_03_09_pigeonOnCompleted = null;
            _add_03_09_wall_clockAnimator = null;
            _add_03_09_pigeonAnimator = null;
            _isCompletedInitialized = false;
        }
    }
}
