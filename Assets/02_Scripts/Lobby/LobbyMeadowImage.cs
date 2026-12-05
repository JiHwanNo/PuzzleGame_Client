using UnityEngine;
using UnityEngine.UI;

/// <summary>일반 로비에서 발자국 흙길과 위아래 버들 울타리를 전장 경계에 맞춰 그린다.</summary>
internal sealed class LobbyMeadowImage : RawImage
{
    // 800×1422 기준 원화에서 스폰 흙길의 끝과 전장의 아래·위 경계를 읽는 좌표다.
    private const float SpawnU = 140f / 800f;
    private const float BottomV = 1f - 876f / 1422f;
    private const float TopV = 1f - 366f / 1422f;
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
        Vector3 columns = new Vector3(screen.xMin, spawnRight, screen.xMax);
        mesh.Clear();
        AddRow(mesh, columns, screen.yMin, 0f);
        AddRow(mesh, columns, board.yMin, BottomV);
        AddRow(mesh, columns, board.yMax, TopV);
        AddRow(mesh, columns, screen.yMax, 1f);

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 2; column++)
            {
                int lowerLeft = row * 3 + column;
                mesh.AddTriangle(lowerLeft, lowerLeft + 3, lowerLeft + 4);
                mesh.AddTriangle(lowerLeft, lowerLeft + 4, lowerLeft + 1);
            }
        }
    }

    /// <summary><paramref name="mesh"/>의 높이 <paramref name="y"/>에 <paramref name="columns"/>의 세 꼭짓점을 원화 높이 <paramref name="v"/>로 연결한다.</summary>
    private void AddRow(VertexHelper mesh, Vector3 columns, float y, float v)
    {
        mesh.AddVert(new Vector3(columns.x, y), color, new Vector2(0f, v));
        mesh.AddVert(new Vector3(columns.y, y), color, new Vector2(SpawnU, v));
        mesh.AddVert(new Vector3(columns.z, y), color, new Vector2(1f, v));
    }
}
