using UnityEngine;

namespace TrafficTown2D.Core
{
    /// <summary>
    /// Unified input helper merging non-intrusive virtual touch button states with existing keyboard controls.
    /// Virtual triggers track Time.frameCount so multiple scripts polling the same tap within a frame all receive it.
    /// </summary>
    public static class GameInputHelper
    {
        public static bool VirtualLeftHeld { get; set; }
        public static bool VirtualRightHeld { get; set; }
        public static bool VirtualUpHeld { get; set; }
        public static bool VirtualDownHeld { get; set; }
        public static bool VirtualGasHeld { get; set; }
        public static bool VirtualBrakeHeld { get; set; }

        private static int spaceDownFrame = -1;
        private static int qDownFrame = -1;
        private static int eDownFrame = -1;
        private static int hDownFrame = -1;
        private static int rDownFrame = -1;
        private static int fDownFrame = -1;
        private static int pDownFrame = -1;
        private static int gDownFrame = -1;
        private static int cDownFrame = -1;

        public static void TriggerSpaceDown() => spaceDownFrame = Time.frameCount;
        public static void TriggerQDown() => qDownFrame = Time.frameCount;
        public static void TriggerEDown() => eDownFrame = Time.frameCount;
        public static void TriggerHDown() => hDownFrame = Time.frameCount;
        public static void TriggerRDown() => rDownFrame = Time.frameCount;
        public static void TriggerFDown() => fDownFrame = Time.frameCount;
        public static void TriggerPDown() => pDownFrame = Time.frameCount;
        public static void TriggerGDown() => gDownFrame = Time.frameCount;
        public static void TriggerCDown() => cDownFrame = Time.frameCount;

        public static float GetVirtualHorizontal()
        {
            float h = 0f;
            if (VirtualLeftHeld) h -= 1f;
            if (VirtualRightHeld) h += 1f;
            return h;
        }

        public static float GetVirtualVertical()
        {
            float v = 0f;
            if (VirtualUpHeld || VirtualGasHeld) v += 1f;
            if (VirtualDownHeld) v -= 1f;
            return v;
        }

        public static bool IsVirtualBrakeHeld() => VirtualBrakeHeld;
        public static bool WasVirtualSpaceDown() => spaceDownFrame == Time.frameCount;
        public static bool WasVirtualQDown() => qDownFrame == Time.frameCount;
        public static bool WasVirtualEDown() => eDownFrame == Time.frameCount;
        public static bool WasVirtualHDown() => hDownFrame == Time.frameCount;
        public static bool WasVirtualRDown() => rDownFrame == Time.frameCount;
        public static bool WasVirtualFDown() => fDownFrame == Time.frameCount;
        public static bool WasVirtualPDown() => pDownFrame == Time.frameCount;
        public static bool WasVirtualGDown() => gDownFrame == Time.frameCount;
        public static bool WasVirtualCDown() => cDownFrame == Time.frameCount;

        public static void ResetAllVirtualInputs()
        {
            VirtualLeftHeld = false;
            VirtualRightHeld = false;
            VirtualUpHeld = false;
            VirtualDownHeld = false;
            VirtualGasHeld = false;
            VirtualBrakeHeld = false;
        }
    }
}
