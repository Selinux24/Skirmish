
namespace Engine.PathFinding.RecastNavigation.Recast
{
    /// <summary>
    /// Allocation free enumerator over the spans of a compact cell
    /// </summary>
    struct CellSpanEnumerator(CompactSpan[] spans, int index, int count)
    {
        private readonly CompactSpan[] spans = spans;
        private readonly int end = index + count;
        private int index = index - 1;

        /// <summary>
        /// Advances to the next span
        /// </summary>
        /// <returns>Returns true while there are spans to iterate</returns>
        public bool MoveNext()
        {
            return ++index < end;
        }
        /// <summary>
        /// Gets the current span and its index
        /// </summary>
        public readonly (CompactSpan Span, int CellIndex) Current => (spans[index], index);
        /// <summary>
        /// Gets the enumerator itself
        /// </summary>
        public readonly CellSpanEnumerator GetEnumerator() => this;
    }

    /// <summary>
    /// Allocation free enumerator over the connections of a compact span
    /// </summary>
    struct SpanConnectionEnumerator(CompactHeightfield heightfield, CompactSpan span, int x, int y)
    {
        private readonly CompactHeightfield heightfield = heightfield;
        private readonly CompactSpan span = span;
        private readonly int x = x;
        private readonly int y = y;
        private int dir = -1;
        private int ax = 0;
        private int ay = 0;
        private int ai = 0;

        /// <summary>
        /// Advances to the next connection
        /// </summary>
        /// <returns>Returns true while there are connections to iterate</returns>
        public bool MoveNext()
        {
            while (++dir < 4)
            {
                if (!span.GetCon(dir, out int con))
                {
                    continue;
                }

                ai = heightfield.GetNeighbourCellIndex(x, y, dir, con, out ax, out ay);

                return true;
            }

            return false;
        }
        /// <summary>
        /// Gets the current connection data
        /// </summary>
        public readonly (int dir, int ax, int ay, int ai, AreaTypes area, CompactSpan s) Current
            => (dir, ax, ay, ai, heightfield.Areas[ai], heightfield.Spans[ai]);
        /// <summary>
        /// Gets the enumerator itself
        /// </summary>
        public readonly SpanConnectionEnumerator GetEnumerator() => this;
    }
}
