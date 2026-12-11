using System.Collections.Generic;
using UnityEngine;
using WellC.Core;
namespace WellC.Unity
{
    [RequireComponent(typeof(WorldBuilder), typeof(GridInput), typeof(GameHud))]
    public sealed class GameSession : MonoBehaviour
    {
        private readonly List<ScrapDropView> drops = new List<ScrapDropView>();
        private WorldBuilder world;
        private GridInput input;
        private float nextMove, messageUntil;
        public ScrapGame Game { get; private set; }
        public StageCampaign Campaign { get; private set; }
        public IReadOnlyList<ScrapDropView> DroppedScrap { get { return drops; } }
        public LevelDefinition Level { get; private set; }
        public LaneSimulation Lanes { get; private set; }
        public WorldBuilder World { get { return world; } }
        public string Message { get; private set; }
        public string EndReason { get; private set; }
        public int RemainingMapScrap
        {
            get { int count=0; foreach(var pickup in world.Pickups)if(pickup.Available)count++;return count; }
        }
        private void Awake()
        {
            Application.runInBackground = true;
            world = GetComponent<WorldBuilder>(); input = GetComponent<GridInput>();
            if (world.Player == null) world.Build();
            Campaign = new StageCampaign(); Game = Campaign.Game;
            Level = new LevelDefinition(); Lanes = new LaneSimulation(Level, System.Environment.TickCount);
            world.Player.Configure(Level,Lanes); Restart();
        }
        private void Update()
        {
            Game.Tick(Time.deltaTime); SyncDrops();
            if (Game.Status != GameStatus.Playing) { input.ResetInput(); world.Player.ShowProtection(false); if (Game.Status == GameStatus.GameOver && string.IsNullOrEmpty(EndReason)) EndReason = "Scrap recovery time expired"; return; }
            foreach(var p in world.Pickups) p.Advance(Time.deltaTime);
            int existingDrops = drops.Count;
            bool moved = false;
            Vector2Int direction = input.ReadDirection();
            if (direction != Vector2Int.zero && Time.unscaledTime >= nextMove) { input.ConsumeMove(); moved = MoveOnly(direction); }
            if (Game.Status == GameStatus.Playing && !CheckWater())
            {
                world.Player.Advance(Time.deltaTime);
                if (Game.Status == GameStatus.Playing && !CheckWater())
                {
                    int damage = Lanes.HazardDamage(world.Player.LogicalX,world.Player.Cell.y,true);
                    if(damage>0) ReceiveHit(damage);
                    if (moved) CollectAtPlayer(existingDrops);
                }
                world.ShowTrafficCrashes(Lanes);
            }
            world.SyncLanes(Lanes);
            world.Player.ShowProtection(Game.Status == GameStatus.Playing && (Game.InvulnerabilitySecondsRemaining>0 || Game.Recovery.IsActive));
            if(Time.unscaledTime>messageUntil) Message="Collect all map scrap, then return to SELL.";
        }
        public bool TryMove(Vector2Int direction)
        {
            if(Game.Status!=GameStatus.Playing || Time.unscaledTime<nextMove)return false;
            int existingDrops=drops.Count;
            bool moved=MoveOnly(direction);
            if(moved && !CheckWater())CollectAtPlayer(existingDrops);
            world.SyncLanes(Lanes);
            return moved;
        }
        private bool MoveOnly(Vector2Int direction)
        {
            if(!world.Player.Move(direction))return false;
            nextMove=Time.unscaledTime+.14f;
            if(!world.Player.Board.IsFallen)
            {
                int damage=Lanes.HazardDamage(world.Player.LogicalX,world.Player.Cell.y);
                if(damage>0)ReceiveHit(damage);
            }
            return true;
        }
        private bool CheckWater()
        {
            if(!world.Player.Board.IsFallen)return false;
            world.Feedback.Splash(world.Player.transform.localPosition);
            world.Player.RecoverFromWater();
            if(Game.Wallet.CarriedScrap>0)ReceiveHit(3);
            Notify("Washed back to safety. Recover nearby scrap!");
            input.ResetInput(); return true;
        }
        private void CollectAtPlayer(int existingDrops)
        {
            if(Game.Status!=GameStatus.Playing || Level.KindAt(world.Player.Cell.y)==LaneKind.River)return;
            foreach(var pickup in world.Pickups)
                if(pickup.TryCollect(world.Player.Cell,Game)) { Notify("Scrap collected: +"+pickup.Amount); world.Feedback.Burst(world.Player.transform.localPosition); }
            for(int i=0;i<existingDrops;i++)
                if(drops[i].Cell==world.Player.Cell && Game.CollectDrop(drops[i].Id))Notify("Dropped scrap recovered!");
            if(world.Player.Cell==Vector2Int.zero)
            {
                long earned=Game.SellScrap(false);
                if(earned>0) { Notify("SOLD! +"+earned.ToString("N0")+" won"); world.Feedback.Burst(world.Player.transform.localPosition,false,true); }
                if(RemainingMapScrap==0 && Game.Drops.Active.Count==0 && Game.CompleteCollection())
                    EndReason="All map scrap collected and returned. Stage 1 complete.";
            }
            SyncDrops();
        }
        private void ReceiveHit(int damage = 3)
        {
            HitResult hit=Game.Hit(damage,world.Player.Cell.x,world.Player.Cell.y,Level); if(hit.Outcome==HitOutcome.Ignored)return;
            world.Player.ShowHit(); world.Feedback.Burst(world.Player.transform.localPosition,true);
            SyncDrops();
            if(hit.Outcome==HitOutcome.RecoveryStarted)Notify("RECOVER NOW! Collect nearby scrap.");
            else Notify("HIT! Lost "+hit.SpentScrap+"; dropped "+hit.DroppedScrap);
            if(Game.Status==GameStatus.GameOver)EndReason="Hit without enough scrap";
        }
        private void SyncDrops()
        {
            for(int i=drops.Count-1;i>=0;i--)
            {
                bool active=false; foreach(var d in Game.Drops.Active)if(d.Id==drops[i].Id)active=true;
                if(!active) { Destroy(drops[i].gameObject); drops.RemoveAt(i); }
            }
            foreach(var data in Game.Drops.Active)
            {
                bool exists=false;foreach(var view in drops)if(view.Id==data.Id)exists=true;
                if(exists)continue;
                Vector2Int cell=world.Player.Cell;
                if(data.HasCell)cell=new Vector2Int(data.X,data.Row);
                var created=world.CreateDrop(data.Id,cell);
                created.ScatterFrom(new Vector3((float)world.Player.LogicalX,world.Player.transform.position.y+.12f,world.Player.Cell.y));
                drops.Add(created);
            }
        }
        public void Restart()
        {
            Campaign.RestartStage(); Lanes.Reset(); world.Feedback.Clear(); SyncDrops(); world.Player.ResetPosition();
            foreach(var p in world.Pickups)p.ResetPickup();
            input.ResetInput(); nextMove=0; EndReason=""; world.SyncLanes(Lanes); world.ResetCamera();
            Notify("Collect every scrap pile and return to SELL.");
        }
        private void LateUpdate() { world.FitCamera(); }
        private void Notify(string value) { Message=value; messageUntil=Time.unscaledTime+3; }
    }
}


