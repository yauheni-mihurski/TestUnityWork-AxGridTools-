using System.Collections.Generic;
using UnityEngine;

namespace Core.Configs
{
    [System.Serializable]
    public class SlotSymbolEntry
    {
        public int id;
        public Sprite sprite;
    }

    [CreateAssetMenu(fileName = "SlotSymbolsConfig", menuName = "Slot/Slot Symbols Config", order = 0)]
    public class SlotSymbolsConfig : ScriptableObject
    {
        public const int SymbolCount = 6;

        [SerializeField] private SlotSymbolEntry[] _symbols = new SlotSymbolEntry[SymbolCount];
        [Header("Reels container background")]
        [SerializeField] private Sprite _backgroundImage;
        [SerializeField] private Color _backgroundImageColor = Color.white;

        [Header("Per-reel visual effects")]
        [Tooltip("Префаб эффекта в центре зоны символа пока рельс крутится (например, CFXR). Создаётся под якорем с правильными анкерами — не сползает при смене разрешения.")]
        [SerializeField] private GameObject _reelEffectPrefab;
        [SerializeField] private Vector3 _reelEffectScale = new Vector3(100f, 300f, 1f);
        [SerializeField] private Vector3 _reelEffectPosition = new Vector3(0f, -100f, 0f);

        [Tooltip("Префаб эффекта остановки рельса (ReelStopEffect). Если не задан — используется кодовая генерация эффекта.")]
        [SerializeField] private GameObject _reelStopEffectPrefab;

        public int Count => _symbols != null ? _symbols.Length : 0;

        public Sprite GetSprite(int index)
        {
            if (_symbols == null || index < 0 || index >= _symbols.Length)
                return null;
            var entry = _symbols[index];
            return entry != null ? entry.sprite : null;
        }

        /// <summary>Возвращает только те спрайты, которые реально назначены (не null).</summary>
        public List<Sprite> GetAvailableSprites()
        {
            var list = new List<Sprite>();
            if (_symbols == null) return list;
            foreach (var entry in _symbols)
            {
                if (entry != null && entry.sprite != null)
                    list.Add(entry.sprite);
            }
            return list;
        }

        public SlotSymbolEntry GetEntry(int index)
        {
            if (_symbols == null || index < 0 || index >= _symbols.Length)
                return null;
            return _symbols[index];
        }

        public Sprite BackgroundImage => _backgroundImage;
        public Color BackgroundImageColor => _backgroundImageColor;
        public GameObject ReelEffectPrefab => _reelEffectPrefab;
        public Vector3 ReelEffectScale => _reelEffectScale;
        public Vector3 ReelEffectPosition => _reelEffectPosition;
        public GameObject ReelStopEffectPrefab => _reelStopEffectPrefab;

        private void OnValidate()
        {
            if (_symbols == null || _symbols.Length != SymbolCount)
                System.Array.Resize(ref _symbols, SymbolCount);
        }
    }
}
