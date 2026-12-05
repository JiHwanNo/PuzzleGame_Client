using System.Collections.Generic;
using System.IO;
using Puzzle.Core;
using TMPro;
using UnityEngine;

/// <summary>로비의 첫 기록 튜토리얼과 리플레이 상대 대전 진입을 담당한다.</summary>
public class LobbyMain : MonoBehaviour
{
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private LobbyDefenseBoard.StagePlan[] _defenseStages = LobbyDefenseBoard.DefaultStages();
    private bool _ready;

    /// <summary>로비 탭이 열리면 방치형 전장을 표시하고 방어전을 시작하거나 이어간다.</summary>
    private System.Collections.IEnumerator Start()
    {
        // 로비를 직접 실행하면 공유 씬이 임시 카메라를 교체한 뒤 전장을 연결한다.
        Transform playButton = _statusText.transform.parent.Find("PlayButton");
        playButton.gameObject.SetActive(false);
        while (Main.Instance == null || CameraController.MainCamera == null)
        {
            yield return null;
        }
        Vector2 lobbyPosition = _statusText.rectTransform.anchoredPosition;
        _statusText.rectTransform.anchoredPosition = Vector2.zero;
        yield return Main.Instance.EnsureLobbyData(_statusText);
        _statusText.rectTransform.anchoredPosition = lobbyPosition;
        LobbyDefenseView field = LobbyDefenseView.Create(_statusText, CameraController.MainCamera, _defenseStages);
        if (field == null)
        {
            _statusText.rectTransform.anchoredPosition = Vector2.zero;
            yield break;
        }
        LobbyNavigation.Create(_statusText, field);
        _ready = true;
    }

    /// <summary>호환 기록을 찾아 튜토리얼 또는 상대 대전을 준비하고 게임 씬으로 이동한다.</summary>
    public void OnClickPlay()
    {
        if (!_ready || Main.Instance == null || Main.Instance.IsMovingScene)
        {
            return;
        }
        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        int entryLives = SpendingCosts.Current.PuzzleEntryLives;
        if (PlayerLives.GetRemaining(now, out int seconds) < entryLives)
        {
            _statusText.text = $"입장 라이프 {entryLives}개 필요 · 다음 충전 {seconds / 60:00}:{seconds % 60:00}";
            return;
        }
        if (!PrepareBattle(null))
        {
            _statusText.text = "게임을 준비하지 못했습니다. 다시 시도해 주세요.";
            return;
        }
        string warning = GetBlockadeWarning();
        if (warning != null)
        {
            DomainManager.Instance.OpenPopup("PopupReady", popup => popup.GetComponent<PopupReady>().ShowBlockade(warning));
            return;
        }
        if (PlayerLives.TrySpend(now))
        {
            Main.Instance.MoveScene(SceneEnum.LobbyScene, SceneEnum.GameScene);
        }
    }

    /// <summary>로컬 기록 경로를 파일명 순으로 정렬해 <paramref name="files"/>에 반환한다.</summary>
    internal static bool TryGetReplayFiles(out string[] files)
    {
        files = System.Array.Empty<string>();
        try
        {
            files = Directory.GetFiles(ReplayStorage.GetReplayDirectoryPath(), "replay_*.json");
            System.Array.Sort(files, System.StringComparer.Ordinal);
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }
        catch (System.Exception exception) when (exception is IOException || exception is System.UnauthorizedAccessException)
        {
            Debug.LogWarning($"[LobbyMain] 리플레이 목록을 읽지 못했습니다. {exception.Message}");
            return false;
        }
    }

    /// <summary><paramref name="ruleAddress"/> 규칙 또는 null이면 모든 규칙의 최신 호환 기록을 찾고, 없으면 첫 기록을 준비한다.</summary>
    internal static bool PrepareBattle(string ruleAddress)
    {
        BattleDefenseSnapshot playerDefense = LobbyDefenseView.CaptureBattleDefense();
        if (playerDefense == null || !playerDefense.IsValid())
        {
            Debug.LogError("[LobbyMain] 현재 방어선 배치를 준비하지 못했습니다.");
            return false;
        }
        Dictionary<string, GameSpec> rules = new Dictionary<string, GameSpec>();
        bool readable = TryGetReplayFiles(out string[] files);
        if (!readable && ruleAddress == null)
        {
            return false;
        }
        for (int i = files.Length - 1; i >= 0; i--)
        {
            ReplayData candidate = ReplayStorage.Load(files[i]);
            if (candidate == null || (ruleAddress != null && candidate.ruleAddress != ruleAddress) ||
                candidate.mode != GameMode.Battle || candidate.timeLimit != GameSpec.BattleDurationSeconds)
            {
                continue;
            }
            if (!rules.TryGetValue(candidate.ruleAddress, out GameSpec spec))
            {
                StageInjection.TryBuildRuleSpec(candidate.ruleAddress, GameMode.Battle, out spec);
                rules.Add(candidate.ruleAddress, spec);
            }
            if (spec == null || !candidate.HasCompatibleBattleRules(spec.pivotSettings, spec.rule.puzzleType == PuzzleType.Link) ||
                (!string.IsNullOrEmpty(candidate.ruleFingerprint) && candidate.ruleFingerprint != spec.RuleFingerprint))
            {
                continue;
            }
            BattleDefenseSnapshot opponentDefense = candidate.playerDefense;
            // Unity는 구형 기록의 비어 있는 직렬화 객체를 버전 0으로 복원할 수 있다.
            if (opponentDefense != null && opponentDefense.Version == 0)
            {
                opponentDefense = null;
            }
            if (opponentDefense != null && !opponentDefense.IsValid())
            {
                continue;
            }
            if (!StageInjection.TryResolveStage(candidate.stageAddress, candidate.stageJson, out spec.stageData))
            {
                continue;
            }
            spec.PlayerDefense = playerDefense;
            spec.OpponentDefense = opponentDefense;
            spec.randomSeed = candidate.randomSeed;
            spec.rule.timeLimit = GameSpec.BattleDurationSeconds;
            StageInjection.Instance.SetPreparedBattle(candidate, spec);
            return true;
        }
        if (ruleAddress == null)
        {
            ruleAddress = "TapMatchRule";
        }
        if (!StageInjection.Instance.MakeGameSpec(ruleAddress, "Stage", GameMode.Battle))
        {
            Debug.LogError("[LobbyMain] 첫 대전용 데이터를 준비하지 못했습니다.");
            return false;
        }
        GameSpec first = StageInjection.Instance.GetGameSpec();
        first.PlayerDefense = playerDefense;
        first.rule.timeLimit = GameSpec.BattleDurationSeconds;
        return true;
    }

    /// <summary>상대와 겨룰 때 양쪽의 봉쇄 여부를 확인해 시작 전에 표시할 안내를 반환한다.</summary>
    internal static string GetBlockadeWarning()
    {
        if (StageInjection.Instance.GetReplayData() == null)
        {
            return null;
        }
        GameSpec spec = StageInjection.Instance.GetGameSpec();
        bool playerBlocked = spec.PlayerDefense != null && spec.PlayerDefense.RouteLength < 0;
        bool opponentBlocked = spec.OpponentDefense != null && spec.OpponentDefense.RouteLength < 0;
        if (!playerBlocked && !opponentBlocked)
        {
            return null;
        }
        string side = playerBlocked ? "내 방어선" : "상대 방어선";
        if (playerBlocked && opponentBlocked)
        {
            side = "양쪽 방어선";
        }
        return side + "의 입구와 출구 사이가 막혀 있어요.\n이 배치로 시작할까요?";
    }

}
