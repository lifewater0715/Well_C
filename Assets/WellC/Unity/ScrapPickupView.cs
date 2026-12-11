using UnityEngine;
using WellC.Core;

namespace WellC.Unity
{
    public sealed class ScrapPickupView : MonoBehaviour
    {
        [SerializeField] private int amount;
        
        [SerializeField] private Vector2Int cell;
        private bool collected;
        public Vector2Int Cell { get { return cell; } }
        public int Amount { get { return amount; } }
        public bool Available { get { return !collected; } }
        public void Configure(Vector2Int position, int count, float respawn)
        {
            cell = position; amount = count;
        }
        public void Advance(float delta)
        {
            
            SetVisible(Available);
        }
        public bool TryCollect(Vector2Int player, ScrapGame game)
        {
            if (!Available || player != cell || !game.CollectScrap(amount)) return false;
            collected = true;
            SetVisible(false);
            return true;
        }
        public void ResetPickup() { collected = false; SetVisible(true); }
        private void SetVisible(bool visible)
        {
            var visual=GetComponent<ScrapVisual>();
            if(visual!=null)visual.SetVisible(visible);
            else GetComponent<Renderer>().enabled=visible;
        }
    }
}
