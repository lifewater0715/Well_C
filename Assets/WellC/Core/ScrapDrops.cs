using System;
using System.Collections.Generic;

namespace WellC.Core
{
    public sealed class ScrapDrop
    {
        public int Id { get; }
        public int Amount { get; }
        public double SecondsRemaining { get; internal set; }
        public bool HasCell { get; }
        public int X { get; }
        public int Row { get; }

        internal ScrapDrop(int id, int amount, double lifetime, BoardCell cell = null)
        {
            Id = id;
            Amount = amount;
            SecondsRemaining = lifetime;
            if (cell != null)
            {
                HasCell = true;
                X = cell.X;
                Row = cell.Row;
            }
        }
    }

    public sealed class ScrapDrops
    {
        private readonly List<ScrapDrop> drops = new List<ScrapDrop>();
        private int nextId = 1;
        public IReadOnlyList<ScrapDrop> Active { get; }

        public ScrapDrops() { Active = drops.AsReadOnly(); }

        internal ScrapDrop Add(int amount, double lifetime, BoardCell cell = null)
        {
            var drop = new ScrapDrop(nextId, amount, lifetime, cell);
            nextId = checked(nextId + 1);
            drops.Add(drop);
            return drop;
        }

        internal ScrapDrop Find(int id) { return drops.Find(drop => drop.Id == id); }
        internal void Remove(ScrapDrop drop) { drops.Remove(drop); }

        internal void Advance(double seconds)
        {
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                drops[i].SecondsRemaining = Math.Max(0, drops[i].SecondsRemaining - seconds);
                if (drops[i].SecondsRemaining == 0) drops.RemoveAt(i);
            }
        }

        // IDs intentionally survive restart so a stale Unity object cannot collect a new drop.
        internal void Reset() { drops.Clear(); }
    }
}
