using R3;
using UnityEngine;

namespace Mains.Views
{
    /// <summary>
    /// ウォールクロックポジションルートのステートマシンビヘイビア
    /// </summary>
    /// <remarks>完了通知用</remarks>
    public class AddWallClock_PositionRootSMBOnCompleted : StateMachineBehaviour, System.IDisposable
    {
        /// <summary>アクション通知</summary>
        private ReactiveCommand<Unit> _onAction;
        /// <summary>アクション通知</summary>
        public ReactiveCommand<Unit> OnAction => _onAction;

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            _onAction.Execute(Unit.Default);
        }

        public void Initialize()
        {
            _onAction = new ReactiveCommand<Unit>();
        }

        public void Dispose()
        {
            _onAction = null;
        }
    }
}
