using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>안전 영역 안에서 시간·점수, 방어 전장, 피벗과 플레이어 보드의 공간을 배분한다.</summary>
internal sealed class BattleHudLayout
{
    private readonly RectTransform _hud;
    private readonly Canvas _canvas;
    private readonly TMP_Text _timer;
    private readonly TMP_Text _score;
    private readonly TMP_Text _hint;
    private readonly RectTransform _track;
    private readonly Image _fill;
    private readonly PuzzleBoardView _board;
    private readonly Camera _camera;
    private readonly bool _hasOpponent;
    private readonly bool _hasField;
    private Rect _lastSafe;
    private Vector2 _lastSize;
    private float _lastScale;
    internal RectTransform FieldHost { get; }
    internal RectTransform PivotHost { get; }

    /// <summary><paramref name="timer"/>, <paramref name="score"/>, <paramref name="hint"/>를 배틀에 맞추고 <paramref name="board"/>와 <paramref name="camera"/>를 연결한다.
    /// <paramref name="hasOpponent"/>와 <paramref name="hasField"/>로 상대 미리보기와 방어 전장의 공간을 정한다.</summary>
    internal BattleHudLayout(TMP_Text timer, TMP_Text score, TMP_Text hint, PuzzleBoardView board, Camera camera, bool hasOpponent, bool hasField)
    {
        _timer = timer;
        _score = score;
        _hint = hint;
        _board = board;
        _camera = camera;
        _hasOpponent = hasOpponent;
        _hasField = hasField;
        _hud = (RectTransform)timer.transform.parent;
        _canvas = timer.canvas.rootCanvas;
        PrepareLabel(timer, 28f, TextAlignmentOptions.Left);
        PrepareLabel(score, 21f, TextAlignmentOptions.Right);
        PrepareLabel(hint, 23f, TextAlignmentOptions.Center);
        score.color = new Color32(190, 229, 225, 255);
        _track = Child("시간 게이지", _hud);
        Image background = _track.gameObject.AddComponent<Image>();
        LagoonUI.Surface(background, new Color32(9, 68, 78, 255));
        background.raycastTarget = false;
        RectTransform inner = Child("남은 시간", _track);
        inner.anchorMin = Vector2.zero;
        inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(4f, 3f);
        inner.offsetMax = new Vector2(-4f, -3f);
        _fill = inner.gameObject.AddComponent<Image>();
        _fill.sprite = AssetManager.Instance.LoadAsset<Sprite>("PivotGaugeFill");
        _fill.type = Image.Type.Filled;
        _fill.fillMethod = Image.FillMethod.Horizontal;
        _fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        _fill.raycastTarget = false;
        FieldHost = Child("방어 전장 영역", _hud);
        FieldHost.gameObject.SetActive(hasField);
        PivotHost = Child("퍼즐 위 피벗", _hud);
        RefreshLayout();
    }

    /// <summary><paramref name="text"/>를 <paramref name="size"/> 크기와 <paramref name="alignment"/> 정렬의 배틀 한 줄 표시로 설정한다.</summary>
    private static void PrepareLabel(TMP_Text text, float size, TextAlignmentOptions alignment)
    {
        text.margin = Vector4.zero;
        text.enableAutoSizing = true;
        text.fontSizeMin = 14f;
        text.fontSizeMax = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = alignment;
        text.color = new Color32(229, 250, 242, 255);
        text.raycastTarget = false;
    }

    /// <summary><paramref name="parent"/> 아래에 <paramref name="name"/> UI 영역을 만든다.</summary>
    private static RectTransform Child(string name, RectTransform parent)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.layer = parent.gameObject.layer;
        RectTransform rect = (RectTransform)child.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    /// <summary>안전 영역의 최상단부터 전장·시간 줄·피벗·퍼즐 순으로 배치하고, 퍼즐 단독 경기에서는 상단에 시간 줄을 둔다.</summary>
    internal void RefreshLayout()
    {
        Rect safe = Screen.safeArea;
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        if (safe.width <= 0f || safe.height <= 0f)
        {
            safe = new Rect(Vector2.zero, screen);
        }
        float scale = _canvas.scaleFactor;
        if ((_lastSafe == safe && _lastSize == screen && _lastScale == scale) || scale <= 0f)
        {
            return;
        }
        _lastSafe = safe;
        _lastSize = screen;
        _lastScale = scale;
        float left = safe.xMin / scale + 18f;
        float bottom = safe.yMin / scale + 14f;
        float top = safe.yMax / scale;
        float width = Mathf.Max(1f, safe.width / scale - 36f);
        const float ribbon = 44f;
        const float timeRow = 60f;
        bool previewBesideClock = !_hasField && _hasOpponent;
        float infoWidth = previewBesideClock ? width - BattleReplayPreview.MaxWidth : width;
        // 구형 대전의 가로 화면에서는 상대 보드 왼쪽 열을 내 퍼즐에 배정해 세로 조작 공간을 확보한다.
        bool previewInRightColumn = previewBesideClock && safe.width > safe.height;
        float reservedTop = previewBesideClock && !previewInRightColumn ? BattleReplayPreview.MaxHeight + 5f : timeRow;
        float available = Mathf.Max(1f, top - bottom - reservedTop - ribbon - 12f);
        float boardHeight = _hasField ? available * 0.60f : available;
        float boardWidth = previewInRightColumn ? infoWidth : width;
        Rect bounds = new Rect(left * scale, bottom * scale, boardWidth * scale, boardHeight * scale);
        Rect fitted = _board.FitBattleBoard(_camera, bounds);
        float pivotY = fitted.yMax / scale + 3f;
        Place(PivotHost, fitted.xMin / scale, pivotY, fitted.width / scale, ribbon);
        float abovePivot = pivotY + ribbon + 3f;
        float infoBottom = _hasField ? abovePivot : top - timeRow;
        float fieldBottom = abovePivot + timeRow;
        Place(FieldHost, safe.xMin / scale, fieldBottom, safe.width / scale, Mathf.Max(1f, top - fieldBottom));
        float clockWidth = Mathf.Min(157f, infoWidth * 0.28f);
        float scoreWidth = Mathf.Min(112f, infoWidth * 0.19f);
        Place(_timer.rectTransform, left, infoBottom + 9f, clockWidth, 40f);
        Place(_track, left + clockWidth + 6f, infoBottom + 20f, Mathf.Max(1f, infoWidth - clockWidth - scoreWidth - 20f), 18f);
        Place(_score.rectTransform, left + infoWidth - scoreWidth, infoBottom + 12f, scoreWidth, 34f);
        Place(_hint.rectTransform, left, abovePivot + 9f, width, 48f);
    }

    /// <summary><paramref name="rect"/>를 화면 왼쪽 아래 기준 <paramref name="x"/>, <paramref name="y"/>에 <paramref name="width"/>와 <paramref name="height"/>로 배치한다.</summary>
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary><paramref name="ratio"/>만큼 시간 게이지를 채우고 <paramref name="ending"/>인 마지막 5초를 강조한다.</summary>
    internal void SetTime(float ratio, bool ending)
    {
        _fill.fillAmount = Mathf.Clamp01(ratio);
        _fill.color = ending ? new Color32(255, 190, 83, 255) : new Color32(100, 236, 211, 255);
    }
}
