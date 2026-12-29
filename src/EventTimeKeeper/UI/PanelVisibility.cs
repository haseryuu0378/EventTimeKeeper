namespace EventTimeKeeper
{
    internal static class PanelVisibility
    {
        // Unnamed layer in Beat Saber 1.40.8, separate from UI, player avatars and notes.
        internal const int Layer = 23;
        internal const int Bit = 1 << Layer;
        internal static int ForCamera(int mask, int uiLayer, bool spectator) =>
            !spectator && (mask & (1 << uiLayer)) != 0 ? mask | Bit : mask & ~Bit;

        internal static int Restore(int mask, int original) => (mask & ~Bit) | (original & Bit);
    }
}
