using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level5
{
    public enum ApproachDirection
    {
        North,
        South,
        East,
        West
    }

    public enum TurnType
    {
        Straight,
        RightTurn,
        LeftTurn
    }

    public class TrafficRoute
    {
        public ApproachDirection EntryDirection { get; }
        public TurnType Turn { get; }
        public Vector3[] Waypoints { get; }
        public float StopLineCoordinate { get; }
        public Vector3 SpawnPosition => Waypoints[0];

        public TrafficRoute(ApproachDirection entry, TurnType turn, Vector3[] waypoints, float stopCoord)
        {
            EntryDirection = entry;
            Turn = turn;
            Waypoints = waypoints;
            StopLineCoordinate = stopCoord;
        }
    }

    public static class TrafficRouteManager
    {
        public const float StopLineDist = 7.6f;

        public static TrafficRoute GetRoute(ApproachDirection entry, TurnType turn)
        {
            switch (entry)
            {
                case ApproachDirection.North:
                    return GetNorthRoute(turn);
                case ApproachDirection.South:
                    return GetSouthRoute(turn);
                case ApproachDirection.East:
                    return GetEastRoute(turn);
                case ApproachDirection.West:
                    return GetWestRoute(turn);
                default:
                    return GetNorthRoute(TurnType.Straight);
            }
        }

        // Indian Left-Hand Traffic (LHT):
        // Roads are 9.6f wide ([-4.8, +4.8]), with dashed lane dividers at ±2.4f.
        // Outer left/through lane sits cleanly at ±3.5f; inner right-turn lane sits cleanly at ±1.5f
        // so vehicles never straddle the ±2.4f dashed divider or clip the 1.35f central podium.
        public const float OuterLaneOffset = 3.5f;
        public const float InnerLaneOffset = 1.5f;

        private static TrafficRoute GetNorthRoute(TurnType turn)
        {
            // Heading South (-Y): left of driver is +X (East side of North leg).
            switch (turn)
            {
                case TurnType.Straight:
                    return new TrafficRoute(ApproachDirection.North, TurnType.Straight, new Vector3[]
                    {
                        new Vector3(OuterLaneOffset, 24f, 0f),
                        new Vector3(OuterLaneOffset, 7.6f, 0f),
                        new Vector3(OuterLaneOffset, 4.0f, 0f),
                        new Vector3(OuterLaneOffset, 0f, 0f),
                        new Vector3(OuterLaneOffset, -4.0f, 0f),
                        new Vector3(OuterLaneOffset, -7.6f, 0f),
                        new Vector3(OuterLaneOffset, -26f, 0f)
                    }, 7.6f);

                case TurnType.LeftTurn:
                    // Tight left onto Eastbound lane (+Y on East leg)
                    return new TrafficRoute(ApproachDirection.North, TurnType.LeftTurn, new Vector3[]
                    {
                        new Vector3(OuterLaneOffset, 24f, 0f),
                        new Vector3(OuterLaneOffset, 7.6f, 0f),
                        new Vector3(OuterLaneOffset, 5.2f, 0f),
                        new Vector3(3.9f, 4.1f, 0f),
                        new Vector3(4.1f, 3.9f, 0f),
                        new Vector3(5.2f, OuterLaneOffset, 0f),
                        new Vector3(7.6f, OuterLaneOffset, 0f),
                        new Vector3(40f, OuterLaneOffset, 0f)
                    }, 7.6f);

                case TurnType.RightTurn:
                    // Wide right around central island onto Westbound lane (-Y on West leg)
                    return new TrafficRoute(ApproachDirection.North, TurnType.RightTurn, new Vector3[]
                    {
                        new Vector3(InnerLaneOffset, 24f, 0f),
                        new Vector3(InnerLaneOffset, 7.6f, 0f),
                        new Vector3(1.6f, 2.5f, 0f),
                        new Vector3(0.8f, -2.0f, 0f),
                        new Vector3(-2.0f, -2.2f, 0f),
                        new Vector3(-4.8f, -InnerLaneOffset, 0f),
                        new Vector3(-7.6f, -InnerLaneOffset, 0f),
                        new Vector3(-40f, -InnerLaneOffset, 0f)
                    }, 7.6f);
            }
            return null;
        }

        private static TrafficRoute GetSouthRoute(TurnType turn)
        {
            // Heading North (+Y): left of driver is -X (West side of South leg).
            switch (turn)
            {
                case TurnType.Straight:
                    return new TrafficRoute(ApproachDirection.South, TurnType.Straight, new Vector3[]
                    {
                        new Vector3(-OuterLaneOffset, -24f, 0f),
                        new Vector3(-OuterLaneOffset, -7.6f, 0f),
                        new Vector3(-OuterLaneOffset, -4.0f, 0f),
                        new Vector3(-OuterLaneOffset, 0f, 0f),
                        new Vector3(-OuterLaneOffset, 4.0f, 0f),
                        new Vector3(-OuterLaneOffset, 7.6f, 0f),
                        new Vector3(-OuterLaneOffset, 26f, 0f)
                    }, -7.6f);

                case TurnType.LeftTurn:
                    // Tight left onto Westbound lane (-Y on West leg)
                    return new TrafficRoute(ApproachDirection.South, TurnType.LeftTurn, new Vector3[]
                    {
                        new Vector3(-OuterLaneOffset, -24f, 0f),
                        new Vector3(-OuterLaneOffset, -7.6f, 0f),
                        new Vector3(-OuterLaneOffset, -5.2f, 0f),
                        new Vector3(-3.9f, -4.1f, 0f),
                        new Vector3(-4.1f, -3.9f, 0f),
                        new Vector3(-5.2f, -OuterLaneOffset, 0f),
                        new Vector3(-7.6f, -OuterLaneOffset, 0f),
                        new Vector3(-40f, -OuterLaneOffset, 0f)
                    }, -7.6f);

                case TurnType.RightTurn:
                    // Wide right around central island onto Eastbound lane (+Y on East leg)
                    return new TrafficRoute(ApproachDirection.South, TurnType.RightTurn, new Vector3[]
                    {
                        new Vector3(-InnerLaneOffset, -24f, 0f),
                        new Vector3(-InnerLaneOffset, -7.6f, 0f),
                        new Vector3(-1.6f, -2.5f, 0f),
                        new Vector3(-0.8f, 2.0f, 0f),
                        new Vector3(2.0f, 2.2f, 0f),
                        new Vector3(4.8f, InnerLaneOffset, 0f),
                        new Vector3(7.6f, InnerLaneOffset, 0f),
                        new Vector3(40f, InnerLaneOffset, 0f)
                    }, -7.6f);
            }
            return null;
        }

        private static TrafficRoute GetEastRoute(TurnType turn)
        {
            // Heading West (-X): left of driver is -Y (South side of East leg).
            switch (turn)
            {
                case TurnType.Straight:
                    return new TrafficRoute(ApproachDirection.East, TurnType.Straight, new Vector3[]
                    {
                        new Vector3(38f, -OuterLaneOffset, 0f),
                        new Vector3(7.6f, -OuterLaneOffset, 0f),
                        new Vector3(4.0f, -OuterLaneOffset, 0f),
                        new Vector3(0f, -OuterLaneOffset, 0f),
                        new Vector3(-4.0f, -OuterLaneOffset, 0f),
                        new Vector3(-7.6f, -OuterLaneOffset, 0f),
                        new Vector3(-40f, -OuterLaneOffset, 0f)
                    }, 7.6f);

                case TurnType.LeftTurn:
                    // Tight left onto Southbound lane (+X on South leg)
                    return new TrafficRoute(ApproachDirection.East, TurnType.LeftTurn, new Vector3[]
                    {
                        new Vector3(38f, -OuterLaneOffset, 0f),
                        new Vector3(7.6f, -OuterLaneOffset, 0f),
                        new Vector3(5.2f, -OuterLaneOffset, 0f),
                        new Vector3(4.1f, -3.9f, 0f),
                        new Vector3(3.9f, -4.1f, 0f),
                        new Vector3(OuterLaneOffset, -5.2f, 0f),
                        new Vector3(OuterLaneOffset, -7.6f, 0f),
                        new Vector3(OuterLaneOffset, -26f, 0f)
                    }, 7.6f);

                case TurnType.RightTurn:
                    // Wide right around central island onto Northbound lane (-X on North leg)
                    return new TrafficRoute(ApproachDirection.East, TurnType.RightTurn, new Vector3[]
                    {
                        new Vector3(38f, -InnerLaneOffset, 0f),
                        new Vector3(7.6f, -InnerLaneOffset, 0f),
                        new Vector3(2.5f, -1.6f, 0f),
                        new Vector3(-2.0f, -0.8f, 0f),
                        new Vector3(-2.2f, 2.0f, 0f),
                        new Vector3(-InnerLaneOffset, 4.8f, 0f),
                        new Vector3(-InnerLaneOffset, 7.6f, 0f),
                        new Vector3(-InnerLaneOffset, 26f, 0f)
                    }, 7.6f);
            }
            return null;
        }

        private static TrafficRoute GetWestRoute(TurnType turn)
        {
            // Heading East (+X): left of driver is +Y (North side of West leg).
            switch (turn)
            {
                case TurnType.Straight:
                    return new TrafficRoute(ApproachDirection.West, TurnType.Straight, new Vector3[]
                    {
                        new Vector3(-38f, OuterLaneOffset, 0f),
                        new Vector3(-7.6f, OuterLaneOffset, 0f),
                        new Vector3(-4.0f, OuterLaneOffset, 0f),
                        new Vector3(0f, OuterLaneOffset, 0f),
                        new Vector3(4.0f, OuterLaneOffset, 0f),
                        new Vector3(7.6f, OuterLaneOffset, 0f),
                        new Vector3(40f, OuterLaneOffset, 0f)
                    }, -7.6f);

                case TurnType.LeftTurn:
                    // Tight left onto Northbound lane (-X on North leg)
                    return new TrafficRoute(ApproachDirection.West, TurnType.LeftTurn, new Vector3[]
                    {
                        new Vector3(-38f, OuterLaneOffset, 0f),
                        new Vector3(-7.6f, OuterLaneOffset, 0f),
                        new Vector3(-5.2f, OuterLaneOffset, 0f),
                        new Vector3(-4.1f, 3.9f, 0f),
                        new Vector3(-3.9f, 4.1f, 0f),
                        new Vector3(-OuterLaneOffset, 5.2f, 0f),
                        new Vector3(-OuterLaneOffset, 7.6f, 0f),
                        new Vector3(-OuterLaneOffset, 26f, 0f)
                    }, -7.6f);

                case TurnType.RightTurn:
                    // Wide right around central island onto Southbound lane (+X on South leg)
                    return new TrafficRoute(ApproachDirection.West, TurnType.RightTurn, new Vector3[]
                    {
                        new Vector3(-38f, InnerLaneOffset, 0f),
                        new Vector3(-7.6f, InnerLaneOffset, 0f),
                        new Vector3(-2.5f, 1.6f, 0f),
                        new Vector3(2.0f, 0.8f, 0f),
                        new Vector3(2.2f, -2.0f, 0f),
                        new Vector3(InnerLaneOffset, -4.8f, 0f),
                        new Vector3(InnerLaneOffset, -7.6f, 0f),
                        new Vector3(InnerLaneOffset, -26f, 0f)
                    }, -7.6f);
            }
            return null;
        }
    }
}
