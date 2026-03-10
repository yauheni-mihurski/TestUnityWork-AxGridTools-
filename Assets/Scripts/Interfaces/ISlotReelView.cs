using System.Collections.Generic;
using UnityEngine;

namespace Core.Interfaces
{
    /// <summary>
    /// View contract for a single reel: display content offset and symbols.
    /// </summary>
    public interface ISlotReelView
    {
        void SetMaskAndContent(RectTransform maskRoot, RectTransform content, float itemHeight);
        void SetSymbols(IReadOnlyList<RectTransform> items);
        void SetContentOffsetY(float offsetY);
        int SymbolCount { get; }
        float ItemHeight { get; }
    }
}
