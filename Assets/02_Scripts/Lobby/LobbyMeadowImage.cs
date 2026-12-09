using UnityEngine;
using UnityEngine.UI;

/// <summary>일반 로비에서 발자국 흙길과 위아래 버들 울타리를 전장 경계에 맞춰 그린다.</summary>
internal sealed class LobbyMeadowImage : RawImage
{
    // 800×1422 기준 원화에서 전장 좌우 여백은 각각 28이고 흙길은 가로 좌표 140에서 끝난다.
    private const float BoardLeftU = 28f / 800f;
    private const float SpawnU = 140f / 800f;
    private const float BoardRightU = 1f - BoardLeftU;
    private const float BottomV = 1f - 876f / 1422f;
    private const float TopV = 1f - 366f / 1422f;
    private const int VerticesPerColumn = 4;
    private Texture _meadow;
    private RectTransform _viewport;

    /// <summary>일반 전투의 <paramref name="meadow"/> 원화를 같은 부모의 <paramref name="viewport"/> 경계에 맞춘다.</summary>
    internal void Bind(Texture meadow, RectTransform viewport)
    {
        _meadow = meadow;
        _viewport = viewport;
        SetVerticesDirty();
    }

    /// <summary><paramref name="mesh"/>에 일반 전투 지형을 그리거나 배치 모드의 숲을 기본 이미지로 표시한다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        if (_meadow == null || texture != _meadow || _viewport == null)
        {
            base.OnPopulateMesh(mesh);
            return;
        }

        Rect screen = rectTransform.rect;
        Rect board = _viewport.rect;
        board.position += _viewport.anchoredPosition - rectTransform.anchoredPosition;
        float spawnRight = board.xMin + board.width * LobbyDefenseBoard.SpawnColumnCount / LobbyDefenseBoard.Width;
        Vector4 heights = new Vector4(screen.yMin, board.yMin, board.yMax, screen.yMax);
        mesh.Clear();
        // 화면이 넓어져도 전장 안의 흙길과 잔디는 같은 셀을 덮고 양옆 여백만 늘어난다.
        AddColumn(mesh, heights, screen.xMin, 0f);
        AddColumn(mesh, heights, board.xMin, BoardLeftU);
        AddColumn(mesh, heights, spawnRight, SpawnU);
        AddColumn(mesh, heights, board.xMax, BoardRightU);
        AddColumn(mesh, heights, screen.xMax, 1f);

        for (int rightColumn = VerticesPerColumn; rightColumn < mesh.currentVertCount; rightColumn += VerticesPerColumn)
        {
            for (int row = 0; row < VerticesPerColumn - 1; row++)
            {
                int lowerRight = rightColumn + row;
                int lowerLeft = lowerRight - VerticesPerColumn;
                mesh.AddTriangle(lowerLeft, lowerLeft + 1, lowerRight + 1);
                mesh.AddTriangle(lowerLeft, lowerRight + 1, lowerRight);
            }
        }
    }

    /// <summary><paramref name="mesh"/>의 가로 위치 <paramref name="x"/>에 <paramref name="heights"/>의 네 높이를 원화 가로 좌표 <paramref name="u"/>로 연결한다.</summary>
    private void AddColumn(VertexHelper mesh, Vector4 heights, float x, float u)
    {
        mesh.AddVert(new Vector3(x, heights.x), color, new Vector2(u, 0f));
        mesh.AddVert(new Vector3(x, heights.y), color, new Vector2(u, BottomV));
        mesh.AddVert(new Vector3(x, heights.z), color, new Vector2(u, TopV));
        mesh.AddVert(new Vector3(x, heights.w), color, new Vector2(u, 1f));
    }
}
