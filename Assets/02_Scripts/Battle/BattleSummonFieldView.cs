using System.Collections.Generic;
using Puzzle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>경기 시작 배치와 각 셀에 있는 정찰병 무리를 축소 전장에 표시합니다.</summary>
internal sealed class BattleSummonFieldView
{
    private readonly BattleSummonField _field;
    private readonly string _title;
    private readonly RectTransform _root;
    private readonly RectTransform _map;
    private readonly TextMeshProUGUI _label;
    private readonly Texture2D _raiderSheet;
    private readonly CellMarker[] _markers;
    private readonly Vector2 _cellSize;
    private int _lastCount = -1;
    private int _lastOccupancyVersion = -1;
    private float _spawnPulseUntil;

    /// <summary>정찰병이 같은 칸을 다시 지날 때 재사용할 아이콘과 마릿수입니다.</summary>
    private sealed class CellMarker
    {
        public RawImage Body;
        public TextMeshProUGUI Number;
        public int Count;
    }

    /// <summary><paramref name="template"/> 아래에 <paramref name="field"/>의 축소 전장을 만들고 <paramref name="isPlayer"/>로 좌우를 정합니다.</summary>
    internal BattleSummonFieldView(TMP_Text template, BattleSummonField field, bool isPlayer)
    {
        _field = field;
        _title = isPlayer ? "내 전장" : "상대 전장";
        RectTransform source = template.rectTransform;
        _root = Rect(_title, source.parent, Vector2.zero, new Vector2(173f, 116f));
        _root.anchoredPosition = source.anchoredPosition + new Vector2(isPlayer ? 0f : 181f, -190f);
        Canvas canvas = _root.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerName = "Ingame";
        Image panel = _root.gameObject.AddComponent<Image>();
        panel.raycastTarget = false;
        Color32 tint = isPlayer ? new Color32(12, 94, 108, 255) : new Color32(112, 63, 54, 255);
        LagoonUI.Surface(panel, tint);

        RectTransform header = Rect("소환 수", _root, new Vector2(4f, -2f), new Vector2(165f, 32f));
        _label = header.gameObject.AddComponent<TextMeshProUGUI>();
        _label.font = template.font;
        _label.enableAutoSizing = true;
        _label.fontSizeMin = 14f;
        _label.fontSizeMax = 22f;
        _label.textWrappingMode = TextWrappingModes.NoWrap;
        _label.alignment = TextAlignmentOptions.Center;
        _label.color = Color.white;
        _label.raycastTarget = false;

        _map = Rect("배치", _root, new Vector2(7f, -34f), new Vector2(159f, 74f));
        RawImage terrain = _map.gameObject.AddComponent<RawImage>();
        terrain.texture = AssetManager.Instance.LoadAsset<Texture2D>("LobbyBattleMeadow");
        terrain.raycastTarget = false;
        BattleDefenseSnapshot defense = field.Defense;
        _cellSize = new Vector2(_map.rect.width / defense.Width, _map.rect.height / defense.Height);
        _markers = new CellMarker[defense.Width * defense.Height];
        _raiderSheet = AssetManager.Instance.LoadAsset<Texture2D>("LobbyRaiders");
        MarkCell(_map, defense, defense.Exit, new Color32(255, 231, 163, 255));
        MarkCell(_map, defense, defense.Entrance, new Color32(255, 231, 163, 255));
        foreach (BattleDefenseSnapshot.PlacedCard card in defense.Cards)
        {
            MarkCell(_map, defense, card.Cell, new Color32(45, 83, 97, 255));
        }
        Refresh();
    }

    /// <summary>정찰병이 소환되거나 이동하면 점유한 칸과 전장 전체 마릿수를 갱신합니다.</summary>
    internal void Refresh()
    {
        if (_lastOccupancyVersion != _field.OccupancyVersion)
        {
            _lastOccupancyVersion = _field.OccupancyVersion;
            int total = _field.Monsters.Count;
            if (_lastCount != total)
            {
                if (total > 0 && total > _lastCount)
                {
                    _spawnPulseUntil = Time.unscaledTime + 0.35f;
                }
                _lastCount = total;
                _label.text = $"{_title} · {total}마리";
            }
            IReadOnlyList<int> counts = _field.CellCounts;
            for (int cell = 0; cell < counts.Count; cell++)
            {
                RefreshCell(cell, counts);
            }
        }
        if (_spawnPulseUntil > 0f)
        {
            float remaining = Mathf.Clamp01((_spawnPulseUntil - Time.unscaledTime) / 0.35f);
            CellMarker entrance = _markers[_field.Defense.Entrance];
            if (entrance != null)
            {
                // 겹친 무리의 숫자가 옆 칸을 덮지 않도록 원래 크기 안에서 소환을 강조한다.
                entrance.Body.rectTransform.localScale = Vector3.one * (1f - 0.3f * remaining);
            }
            if (remaining == 0f)
            {
                _spawnPulseUntil = 0f;
            }
        }
    }

    /// <summary><paramref name="counts"/>에 따라 <paramref name="cell"/>의 표식을 숨기거나 정찰병과 무리 수를 표시합니다.</summary>
    private void RefreshCell(int cell, IReadOnlyList<int> counts)
    {
        int occupants = counts[cell];
        CellMarker marker = _markers[cell];
        if (occupants == 0)
        {
            if (marker != null && marker.Count > 0)
            {
                marker.Count = 0;
                marker.Body.gameObject.SetActive(false);
            }
            return;
        }
        if (marker == null)
        {
            marker = CreateMarker(cell);
            _markers[cell] = marker;
        }

        // 이웃이 비었을 때만 확대해 인접한 무리의 위치와 숫자가 겹치지 않게 합니다.
        float scale = HasAdjacentGroup(cell, counts) ? 0.94f : 1.85f;
        Vector2 size = _cellSize * scale;
        if (marker.Body.rectTransform.sizeDelta != size)
        {
            marker.Body.rectTransform.sizeDelta = size;
        }
        if (marker.Count == occupants)
        {
            return;
        }
        marker.Count = occupants;
        marker.Body.gameObject.SetActive(true);
        bool grouped = occupants > 1;
        marker.Body.texture = grouped ? null : _raiderSheet;
        marker.Body.color = grouped ? new Color32(78, 43, 29, 255) : Color.white;
        marker.Number.gameObject.SetActive(grouped);
        if (grouped)
        {
            marker.Number.SetText("{0}", occupants);
        }
    }

    /// <summary><paramref name="cell"/> 가운데에 정찰병 한 마리와 겹친 무리의 마릿수를 번갈아 표시할 표식을 만듭니다.</summary>
    private CellMarker CreateMarker(int cell)
    {
        RectTransform rect = Rect("정찰병 " + cell, _map, CellCenter(_map, _field.Defense, cell), _cellSize);
        rect.pivot = new Vector2(0.5f, 0.5f);
        RawImage body = rect.gameObject.AddComponent<RawImage>();
        body.uvRect = new Rect(0f, 0.5f, 1f / 3f, 0.5f);
        body.raycastTarget = false;
        RectTransform digits = Rect("마릿수", rect, Vector2.zero, Vector2.zero);
        digits.anchorMin = Vector2.zero;
        digits.anchorMax = Vector2.one;
        digits.offsetMin = digits.offsetMax = Vector2.zero;
        TextMeshProUGUI number = digits.gameObject.AddComponent<TextMeshProUGUI>();
        number.font = _label.font;
        number.enableAutoSizing = true;
        number.fontSizeMin = 2f;
        number.fontSizeMax = 16f;
        number.textWrappingMode = TextWrappingModes.NoWrap;
        number.alignment = TextAlignmentOptions.Center;
        number.color = new Color32(255, 242, 191, 255);
        number.raycastTarget = false;
        return new CellMarker { Body = body, Number = number };
    }

    /// <summary><paramref name="counts"/>에서 <paramref name="cell"/> 주변 여덟 칸에 다른 무리가 있는지 확인합니다.</summary>
    private bool HasAdjacentGroup(int cell, IReadOnlyList<int> counts)
    {
        int width = _field.Defense.Width;
        int column = cell % width;
        int row = cell / width;
        int lastColumn = Mathf.Min(width - 1, column + 1);
        int lastRow = Mathf.Min(_field.Defense.Height - 1, row + 1);
        for (int y = Mathf.Max(0, row - 1); y <= lastRow; y++)
        {
            for (int x = Mathf.Max(0, column - 1); x <= lastColumn; x++)
            {
                int neighbor = y * width + x;
                if (neighbor != cell && counts[neighbor] > 0)
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>이 전장이 생성한 HUD를 제거합니다.</summary>
    internal void Dispose()
    {
        if (_root != null)
        {
            Object.Destroy(_root.gameObject);
        }
    }

    /// <summary><paramref name="map"/>에 <paramref name="defense"/>의 <paramref name="cell"/>을 <paramref name="color"/>로 표시합니다.</summary>
    private static void MarkCell(RectTransform map, BattleDefenseSnapshot defense, int cell, Color color)
    {
        RectTransform marker = Rect("셀", map, CellCenter(map, defense, cell), new Vector2(6f, 6f));
        marker.pivot = new Vector2(0.5f, 0.5f);
        Image image = marker.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    /// <summary><paramref name="defense"/>의 <paramref name="cell"/> 중앙을 <paramref name="map"/> 안쪽 좌표로 변환합니다.</summary>
    private static Vector2 CellCenter(RectTransform map, BattleDefenseSnapshot defense, int cell)
    {
        float x = (cell % defense.Width + 0.5f) / defense.Width;
        float y = (cell / defense.Width + 0.5f) / defense.Height;
        return new Vector2(map.rect.width * x, -map.rect.height * y);
    }

    /// <summary><paramref name="parent"/> 왼쪽 위에서 <paramref name="position"/>에 <paramref name="name"/> 영역을 <paramref name="size"/>로 만듭니다.</summary>
    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject item = new GameObject(name, typeof(RectTransform));
        item.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)item.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
