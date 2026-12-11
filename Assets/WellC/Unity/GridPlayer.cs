using UnityEngine;
using WellC.Core;
using WellC.Unity.Visuals;
namespace WellC.Unity
{
    // Owns the logical player; the animation component moves only its child rig.
    public sealed class GridPlayer : MonoBehaviour
    {
        private LevelDefinition level = new LevelDefinition();
        private BoardPlayer board = new BoardPlayer();
        private LaneSimulation lanes = new LaneSimulation();
        public BoardPlayer Board { get { return board; } }
        public double LogicalX { get { return board.X; } }
        public Vector2Int Cell { get { return new Vector2Int(board.CellX, board.Row); } }
        public void Configure(LevelDefinition level, LaneSimulation simulation) { this.level = level; board = new BoardPlayer(level); lanes = simulation; ResetPosition(); }
        public void ResetPosition() { board.Reset(); SyncPosition(); GetComponent<WorkerAnimation>().ResetPose(); }
        public bool Move(Vector2Int direction)
        {
            Vector3 previous = transform.position;
            if (!board.Move(direction.x, direction.y, lanes)) return false;
            SyncPosition();
            GetComponent<WorkerAnimation>().Step(previous, direction);
            return true;
        }
        public void Advance(double seconds) { board.Advance(lanes, seconds); SyncPosition(); }
        public bool RecoverFromWater()
        {
            Vector3 previous = transform.position;
            if (!board.RecoverFromWater(lanes)) return false;
            SyncPosition();
            var animation = GetComponent<WorkerAnimation>();
            animation.Step(previous, Vector2Int.down);
            animation.Hit();
            return true;
        }
        private void SyncPosition()
        {
            float height = .65f;
            if (level.KindAt(board.Row) == LaneKind.River) height = 1.04f;
            transform.localPosition = new Vector3((float)board.X, height, board.Row);
        }
        public void ShowProtection(bool state) { GetComponent<WorkerAnimation>().SetProtection(state); }
        public void ShowHit() { GetComponent<WorkerAnimation>().Hit(); }
    }
}
