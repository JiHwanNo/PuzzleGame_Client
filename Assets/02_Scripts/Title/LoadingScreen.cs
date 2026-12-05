using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로딩 시작 시 내장 일러스트 한 장면을 뽑고 화면 비율과 안전 영역에 맞춰 그림과 진행 상태를 표시한다.</summary>
public sealed class LoadingScreen : MonoBehaviour
{
    [SerializeField] private RawImage _artwork;
    [SerializeField] private RectTransform _safeArea;
    [SerializeField] private Image _fill;
    [SerializeField] private TMP_Text _caption;

    private static readonly string[] ArtNames = { "CastleTrail", "FireflyForest", "LilyVoyage", "KiteHill", "CrystalGrotto" };
    private static readonly System.Random ArtRandom = new System.Random();
    private static int _lastArt = -1;
    private Vector2Int _viewport;
    private Rect _insets;

    internal TMP_Text Caption => _caption;

    /// <summary>직전 장면을 제외한 후보 중 균등하게 뽑고 첫 프레임의 화면 크기를 적용한다.</summary>
    private void Awake()
    {
        int artIndex;
        if (_lastArt < 0)
        {
            artIndex = ArtRandom.Next(ArtNames.Length);
        }
        else
        {
            artIndex = ArtRandom.Next(ArtNames.Length - 1);
            if (artIndex >= _lastArt)
            {
                artIndex++;
            }
        }
        _lastArt = artIndex;
        _artwork.texture = AssetManager.Instance.LoadResource<Texture2D>("Texture/Loading/" + ArtNames[artIndex]);
        if (_artwork.texture == null)
        {
            _artwork.color = new Color32(8, 76, 90, 255);
        }
        UpdateLayout();
    }

    /// <summary>화면을 접거나 회전하면서 바뀐 뷰포트와 안전 영역을 그리기 전에 반영한다.</summary>
    private void LateUpdate() => UpdateLayout();

    /// <summary>완료한 작업 비율 <paramref name="progress"/>만큼 게이지를 채우고 재시도 중에는 마지막 도달 위치를 유지한다.</summary>
    internal void SetProgress(float progress) => _fill.fillAmount = Mathf.Max(_fill.fillAmount, Mathf.Clamp01(progress));

    /// <summary>게이지와 안내는 안전 영역에 배치하고 같은 장면의 구도를 현재 화면에 맞춰 자른다.</summary>
    private void UpdateLayout()
    {
        Vector2Int viewport = new Vector2Int(Screen.width, Screen.height);
        Rect safe = Screen.safeArea;
        if (viewport.x <= 0 || viewport.y <= 0 || (viewport == _viewport && safe == _insets))
        {
            return;
        }
        _viewport = viewport;
        _insets = safe;
        _safeArea.anchorMin = new Vector2(safe.xMin / viewport.x, safe.yMin / viewport.y);
        _safeArea.anchorMax = new Vector2(safe.xMax / viewport.x, safe.yMax / viewport.y);

        Texture texture = _artwork.texture;
        if (texture == null)
        {
            return;
        }
        // 세로에서는 좌우를 같은 폭으로 자르고, 가로에서는 토끼 귀와 소품 위쪽에 여백을 남긴다.
        float aspect = (float)viewport.x / viewport.y;
        float textureAspect = (float)texture.width / texture.height;
        float width = Mathf.Min(1f, aspect / textureAspect);
        float height = Mathf.Min(1f, textureAspect / aspect);
        _artwork.uvRect = new Rect((1f - width) * 0.5f, (1f - height) * 0.6f, width, height);
    }
}
