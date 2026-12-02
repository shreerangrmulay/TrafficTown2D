using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level6
{
    public class EnvironmentalHazardController : MonoBehaviour
    {
        public static EnvironmentalHazardController Instance { get; private set; }

        [Header("Hazard Containers")]
        [SerializeField] private GameObject floodZoneObject;
        [SerializeField] private GameObject mudZoneObject;
        [SerializeField] private GameObject fallenTreeObject;
        [SerializeField] private GameObject roadClosureObject;
        [SerializeField] private GameObject debrisContainer;

        private FloodHazardZone[] floodZones;
        private MudHazardZone[] mudZones;
        private FallenTreeBlockage[] fallenTrees;
        private RoadClosureBarrier[] closureBarriers;
        private DebrisHazard[] debrisHazards;

        public event Action<string> HazardAlertTriggered;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnvironmentalHazard.HazardWarningBroadcasted += OnHazardWarning;
        }

        private void OnDestroy()
        {
            EnvironmentalHazard.HazardWarningBroadcasted -= OnHazardWarning;
        }

        private void OnHazardWarning(string message)
        {
            HazardAlertTriggered?.Invoke(message);
        }

        private void EnsureHazardListsCached()
        {
            if (floodZones == null || floodZones.Length == 0) floodZones = GetComponentsInChildren<FloodHazardZone>(true);
            if (mudZones == null || mudZones.Length == 0) mudZones = GetComponentsInChildren<MudHazardZone>(true);
            if (fallenTrees == null || fallenTrees.Length == 0) fallenTrees = GetComponentsInChildren<FallenTreeBlockage>(true);
            if (closureBarriers == null || closureBarriers.Length == 0) closureBarriers = GetComponentsInChildren<RoadClosureBarrier>(true);
            if (debrisHazards == null || debrisHazards.Length == 0) debrisHazards = GetComponentsInChildren<DebrisHazard>(true);
        }

        private static void SetGroupActive<T>(T[] items, bool active) where T : Component
        {
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) items[i].gameObject.SetActive(active);
            }
        }

        public void ConfigureMissionHazards(int missionIndex)
        {
            EnsureHazardListsCached();

            // Reset approach warnings & avoidance state on all child hazards
            var hazards = GetComponentsInChildren<EnvironmentalHazard>(true);
            for (int i = 0; i < hazards.Length; i++)
            {
                hazards[i].ResetWarning();
                if (hazards[i] is MudHazardZone mud) mud.ResetMudZone();
                else if (hazards[i] is DebrisHazard deb) deb.ResetDebrisZone();
            }

            switch (missionIndex)
            {
                case 1:
                    // Mission 1: Heavy rain + road mud patch on curved valley road
                    SetGroupActive(floodZones, false);
                    SetGroupActive(mudZones, true);
                    SetGroupActive(fallenTrees, false);
                    SetGroupActive(closureBarriers, false);
                    SetGroupActive(debrisHazards, false);
                    break;

                case 2:
                    // Mission 2: Flooded route on Fork Left + mud & debris on detour
                    SetGroupActive(floodZones, true);
                    SetGroupActive(mudZones, true);
                    SetGroupActive(fallenTrees, false);
                    SetGroupActive(closureBarriers, false);
                    SetGroupActive(debrisHazards, true);
                    break;

                case 3:
                    // Mission 3: Fog & wind around roundabout & curves + road debris
                    SetGroupActive(floodZones, false);
                    SetGroupActive(mudZones, false);
                    SetGroupActive(fallenTrees, false);
                    SetGroupActive(closureBarriers, false);
                    SetGroupActive(debrisHazards, true);
                    break;

                case 4:
                    // Mission 4: Storm damage with fallen tree, road closure, mud, and debris
                    SetGroupActive(floodZones, false);
                    SetGroupActive(mudZones, true);
                    SetGroupActive(fallenTrees, true);
                    SetGroupActive(closureBarriers, true);
                    SetGroupActive(debrisHazards, true);
                    break;

                case 5:
                    // Mission 5: Grand Finale - all storm hazards active except Mission 4 fallen tree & barricade
                    SetGroupActive(floodZones, true);
                    SetGroupActive(mudZones, true);
                    SetGroupActive(fallenTrees, false);
                    SetGroupActive(closureBarriers, false);
                    SetGroupActive(debrisHazards, true);
                    break;
            }
        }

        public void ConfigureForMission(int missionIndex) => ConfigureMissionHazards(missionIndex);

        public void BindHazards(FloodHazardZone[] floods, MudHazardZone[] muds, FallenTreeBlockage[] trees, RoadClosureBarrier[] barriers, DebrisHazard[] debrises)
        {
            floodZones = floods;
            mudZones = muds;
            fallenTrees = trees;
            closureBarriers = barriers;
            debrisHazards = debrises;

            if (floods != null && floods.Length > 0) floodZoneObject = floods[0].gameObject;
            if (muds != null && muds.Length > 0) mudZoneObject = muds[0].gameObject;
            if (trees != null && trees.Length > 0) fallenTreeObject = trees[0].gameObject;
            if (barriers != null && barriers.Length > 0) roadClosureObject = barriers[0].gameObject;
            if (debrises != null && debrises.Length > 0) debrisContainer = debrises[0].gameObject;
        }
    }
}
