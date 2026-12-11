using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WellC.Core;

namespace WellC.Unity.Visuals
{
    public sealed class LaneAttackPresentation : MonoBehaviour
    {
        [SerializeField] private Material surface;
        [SerializeField] private Mesh warningTile, impactTile, attackLight;
        private readonly LevelDefinition level = new LevelDefinition();
        private readonly LaneAttackPhase[,] tiles = new LaneAttackPhase[LevelDefinition.MaxX - LevelDefinition.MinX + 1, LevelDefinition.LastRow + 1];
        private readonly List<MeshFilter> markers = new List<MeshFilter>();
        private readonly List<MeshFilter> lights = new List<MeshFilter>();
        private readonly List<LaneAttackPhase> previousPhases = new List<LaneAttackPhase>();
        private LaneAttackPhase previousArtilleryPhase;
        private int previousArtilleryShot;

        public void Configure(Material material)
        {
            surface = material;
            warningTile = CrossingMeshFactory.AttackTile(false);
            impactTile = CrossingMeshFactory.AttackTile(true);
            attackLight = CrossingMeshFactory.AttackLight();
        }

        public void Sync(LaneSimulation simulation, GameFeedback feedback)
        {
            Array.Clear(tiles, 0, tiles.Length);
            int lightCount = 0;
            for (int i = 0; i < simulation.Attacks.Count; i++)
            {
                LaneAttack attack = simulation.Attacks[i];
                if (i == previousPhases.Count) previousPhases.Add(LaneAttackPhase.Ready);
                if (attack.Phase == LaneAttackPhase.Warning || attack.Phase == LaneAttackPhase.Impact)
                {
                    MarkFootprint(attack);
                    if (attack.Phase == LaneAttackPhase.Warning && attack.Kind != LaneAttackKind.TankSweep && attack.PhaseProgress > .72)
                        ShowAttackLight(UseView(lights, lightCount++, attackLight, "Attack light"), attack);
                    if (attack.Phase == LaneAttackPhase.Impact && previousPhases[i] != attack.Phase && feedback != null)
                    {
                        var position = new Vector3(attack.TargetX, MarkerHeight(attack.TargetRow) + .15f, attack.TargetRow);
                        feedback.Burst(position, true);
                    }
                }
                previousPhases[i] = attack.Phase;
            }
            ArtillerySimulation artillery = simulation.Artillery;
            if (artillery.Phase == LaneAttackPhase.Warning || artillery.Phase == LaneAttackPhase.Impact)
            {
                int x = artillery.TargetX, row = artillery.TargetRow;
                if (tiles[x - LevelDefinition.MinX, row] != LaneAttackPhase.Impact)
                    tiles[x - LevelDefinition.MinX, row] = artillery.Phase;
                Vector3 target = new Vector3(x, MarkerHeight(row) + .15f, row);
                if (artillery.Phase == LaneAttackPhase.Warning && artillery.PhaseProgress > .7)
                {
                    MeshFilter shell = UseView(lights, lightCount++, attackLight, "Falling artillery shell");
                    float progress = Mathf.InverseLerp(.7f, 1, (float)artillery.PhaseProgress);
                    shell.transform.localPosition = target + Vector3.up * (1 - progress) * 6;
                    shell.transform.localRotation = Quaternion.Euler(0, 0, -90);
                }
                if (artillery.Phase == LaneAttackPhase.Impact)
                {
                    MeshFilter flash = UseView(lights, lightCount++, attackLight, "Artillery explosion flash");
                    flash.transform.localPosition = target;
                    flash.transform.localRotation = Quaternion.identity;
                    flash.transform.localScale = Vector3.one * Mathf.Lerp(5, 1, (float)artillery.PhaseProgress);
                    if ((previousArtilleryPhase != LaneAttackPhase.Impact || previousArtilleryShot != artillery.ShotId) && feedback != null)
                        feedback.Burst(target, true);
                }
            }
            previousArtilleryPhase = artillery.Phase;
            previousArtilleryShot = artillery.ShotId;
            HideUnused(lights, lightCount);

            int markerCount = 0;
            for (int row = 0; row <= LevelDefinition.LastRow; row++)
            for (int x = LevelDefinition.MinX; x <= LevelDefinition.MaxX; x++)
            {
                LaneAttackPhase phase = tiles[x - LevelDefinition.MinX, row];
                if (phase != LaneAttackPhase.Impact && phase != LaneAttackPhase.Warning) continue;
                Mesh mesh = warningTile;
                if (phase == LaneAttackPhase.Impact) mesh = impactTile;
                MeshFilter view = UseView(markers, markerCount++, mesh, "Attack area marker");
                view.transform.localPosition = new Vector3(x, MarkerHeight(row), row);
            }
            HideUnused(markers, markerCount);
        }

        private void MarkFootprint(LaneAttack attack)
        {
            int minX = Mathf.Max(attack.MinX, LevelDefinition.MinX), maxX = Mathf.Min(attack.MaxX, LevelDefinition.MaxX);
            int minRow = Mathf.Max(attack.MinRow, 0), maxRow = Mathf.Min(attack.MaxRow, LevelDefinition.LastRow);
            for (int row = minRow; row <= maxRow; row++)
            for (int x = minX; x <= maxX; x++)
            {
                if (tiles[x - LevelDefinition.MinX, row] != LaneAttackPhase.Impact)
                    tiles[x - LevelDefinition.MinX, row] = attack.Phase;
            }
        }

        private void ShowAttackLight(MeshFilter view, LaneAttack attack)
        {
            float progress = Mathf.InverseLerp(.72f, 1, (float)attack.PhaseProgress);
            Vector3 start = new Vector3((float)attack.OriginX, .71f, attack.OriginRow);
            Vector3 target = new Vector3(attack.TargetX, MarkerHeight(attack.TargetRow) + .07f, attack.TargetRow);
            Vector3 position = Vector3.Lerp(start, target, progress);
            if (attack.Kind == LaneAttackKind.TankShell) position.y += Mathf.Sin(progress * Mathf.PI) * .56f;
            view.transform.localPosition = position;
            if ((target - start).sqrMagnitude > .0001f)
                view.transform.localRotation = Quaternion.FromToRotation(Vector3.right, target - start);
        }

        private float MarkerHeight(int row)
        {
            LaneKind kind = level.KindAt(Mathf.Clamp(row, 0, LevelDefinition.LastRow));
            if (kind == LaneKind.River) return .53f;
            if (kind == LaneKind.Railroad) return .30f;
            return .105f;
        }

        private MeshFilter UseView(List<MeshFilter> pool, int index, Mesh mesh, string label)
        {
            if (index == pool.Count)
            {
                var go = new GameObject(label);
                go.transform.SetParent(transform, false);
                pool.Add(go.AddComponent<MeshFilter>());
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = surface;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            MeshFilter view = pool[index];
            view.gameObject.name = label;
            view.transform.localScale = Vector3.one;
            if (view.sharedMesh != mesh) view.sharedMesh = mesh;
            if (!view.gameObject.activeSelf) view.gameObject.SetActive(true);
            return view;
        }

        private static void HideUnused(List<MeshFilter> pool, int used)
        {
            for (int i = used; i < pool.Count; i++)
                if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
        }
    }
}
