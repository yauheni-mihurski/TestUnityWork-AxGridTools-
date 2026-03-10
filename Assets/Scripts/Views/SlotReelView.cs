using System.Collections.Generic;
using Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;

namespace Core.Views
{
    /// <summary>
    /// View for a single reel. Only displays state: receives content offset and applies it (including wrap).
    /// Knows nothing about Model, Presenter, or UseCase.
    /// </summary>
    public class SlotReelView : MonoBehaviour, ISlotReelView
    {
        [SerializeField] private RectTransform _maskRoot;
        [SerializeField] private RectTransform _content;
        [SerializeField] private float _itemHeight = 200f;

        private List<RectTransform> _items = new List<RectTransform>();
        private float _contentOffsetY;
        private int _symbolCount;
        private float _lastWrappedOffsetY = float.MinValue;
        private float _displayOffsetY;
        private float _targetOffsetY;

        /// <summary>
        /// Setup mask, content and item height; fills _items from content children.
        /// </summary>
        public void SetMaskAndContent(RectTransform maskRoot, RectTransform content, float itemHeight)
        {
            _maskRoot = maskRoot;
            _content = content;
            _itemHeight = itemHeight;
            _items.Clear();
            if (_content != null)
            {
                foreach (Transform t in _content)
                    _items.Add(t as RectTransform);
                _symbolCount = _items.Count;
            }
            _contentOffsetY = _symbolCount > 0 ? _itemHeight : 0f;
            _lastWrappedOffsetY = _contentOffsetY;
            _displayOffsetY = _contentOffsetY;
            _targetOffsetY = _contentOffsetY;
            ApplyOffset();
        }

        public void SetSymbols(IReadOnlyList<RectTransform> items)
        {
            _items.Clear();
            if (items != null)
                _items.AddRange(items);
            _symbolCount = _items.Count;
        }

        /// <summary>
        /// Set content offset. Model sends value in [0, itemHeight] (old View: Y never above 180).
        /// Order like old View: set position, then shift if boundary crossed, then ApplyOffset once.
        /// </summary>
        public void SetContentOffsetY(float offsetY)
        {
            if (_symbolCount == 0) return;
            bool needShiftDown = false;
            bool needShiftUp = false;
            if (_lastWrappedOffsetY > float.MinValue + 1f)
            {
                float delta = offsetY - _lastWrappedOffsetY;
                if (delta > _itemHeight * 0.5f) needShiftDown = true;
                else if (delta < -_itemHeight * 0.5f) needShiftUp = true;
            }
            _lastWrappedOffsetY = offsetY;

            _contentOffsetY = offsetY;
            _displayOffsetY = offsetY;
            _targetOffsetY = offsetY;
            if (needShiftDown) ShiftItemsDown();
            else if (needShiftUp) ShiftItemsUp();
            ApplyOffset();
        }

        public int SymbolCount => _symbolCount;
        public float ItemHeight => _itemHeight;

        private void ShiftItemsUp()
        {
            if (_symbolCount == 0) return;
            var first = _items[0];
            first.SetAsLastSibling();
            _items.RemoveAt(0);
            _items.Add(first);
            for (int i = 0; i < _symbolCount; i++)
                _items[i].anchoredPosition = new Vector2(_items[i].anchoredPosition.x, -i * _itemHeight);
        }

        private void ShiftItemsDown()
        {
            if (_symbolCount == 0) return;
            var last = _items[_symbolCount - 1];
            last.SetAsFirstSibling();
            _items.RemoveAt(_symbolCount - 1);
            _items.Insert(0, last);
            for (int i = 0; i < _symbolCount; i++)
                _items[i].anchoredPosition = new Vector2(_items[i].anchoredPosition.x, -i * _itemHeight);
        }

        private void ApplyOffset()
        {
            if (_content == null) return;
            var p = _content.anchoredPosition;
            p.y = _contentOffsetY;
            _content.anchoredPosition = p;
        }
    }
}
