using Puzzle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>경기 시작 배치와 입구에 소환된 몬스터 무리를 축소 전장에 표시합니다.</summary>
internal sealed class BattleSummonFieldView
{
    private readonly BattleSummonField _field;
    private readonly string _title;
    private readonly RectTransform _root;
    private readonly RectTransform _raider;
    private readonly TextMeshProUGUI _label;
    private int _lastCount = -1;
    private float _pulseStarted;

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

        RectTransform map = Rect("배치", _root, new Vector2(7f, -34f), new Vector2(159f, 74f));
        RawImage terrain = map.gameObject.AddComponent<RawImage>();
        terrain.texture = AssetManager.Instance.LoadAsset<Texture2D>("LobbyBattleMeadow");
        terrain.raycastTarget = false;
        BattleDefenseSnapshot defense = field.Defense;
        MarkCell(map, defense, defense.Exit, new Color32(255, 231, 163, 255));
        MarkCell(map, defense, defense.Entrance, new Color32(255, 231, 163, 255));
        foreach (BattleDefenseSnapshot.PlacedCard card in defense.Cards)
        {
            MarkCell(map, defense, card.Cell, new Color32(45, 83, 97, 255));
        }

        _raider = Rect("입구 정찰병", map, Vector2.zero, new Vector2(29f, 29f));
        _raider.pivot = new Vector2(0.5f, 0.5f);
        RawImage body = _raider.gameObject.AddComponent<RawImage>();
        body.texture = AssetManager.Instance.LoadAsset<Texture2D>("LobbyRaiders");
        body.uvRect = new Rect(0f, 0.5f, 1f / 3f, 0.5f);
        body.raycastTarget = false;
        Refresh();
    }

    /// <summary>소환 수가 바뀌면 같은 입구에 겹친 몬스터를 한 아이콘과 정확한 마릿수로 표시합니다.</summary>
    internal void Refresh()
    {
        int count = _field.Monsters.Count;
        if (_lastCount != count)
        {
            _lastCount = count;
            _label.text = $"{_title} · {count}마리";
            _raider.gameObject.SetActive(count > 0);
            if (count > 0)
            {
                RectTransform map = (RectTransform)_raider.parent;
                _raider.anchoredPosition = CellCenter(map, _field.Defense, _field.Monsters[count - 1].Cell);
                _pulseStarted = Time.unscaledTime;
            }
        }
        if (count > 0)
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - _pulseStarted) / 0.35f);
            _raider.localScale = Vector3.one * (1f + 0.4f * Mathf.Sin(progress * Mathf.PI));
        }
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
        // 양 끝 열에도 정찰병 전신이 들어갈 여백을 둡니다.
        float x = (cell % defense.Width + 0.5f) / defense.Width;
        float y = (cell / defense.Width + 0.5f) / defense.Height;
        return new Vector2(Mathf.Lerp(12f, map.rect.width - 12f, x), -Mathf.Lerp(8f, map.rect.height - 8f, y));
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
