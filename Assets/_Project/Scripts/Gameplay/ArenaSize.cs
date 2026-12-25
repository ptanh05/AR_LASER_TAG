namespace ARLaserTag.Gameplay
{
    /// <summary>
    /// Kích thước sân (mét). Gốc sân nằm giữa cạnh gần, sân trải theo +Z:
    /// x từ -Width/2 đến Width/2, z từ 0 đến Length.
    /// </summary>
    public readonly struct ArenaSize
    {
        public ArenaSize(float width, float length)
        {
            Width = width;
            Length = length;
        }

        public float Width { get; }
        public float Length { get; }
    }
}
