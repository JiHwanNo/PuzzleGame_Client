using System.Globalization;
using Puzzle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 메인에서 지난 대전을 고르고 당시 상대 방어선의 전투를 재생한다.</summary>
internal sealed partial class LobbyNavigation
{
    private GameObject _historyEntry;
    private CanvasGroup _historyMainInput;
    private RectTransform _historyPanel;
    private RectTransform _historyList;
    private RectTransform _historyPlayback;
    private TMP_Text _historyTitle;
    private TMP_Text _historyStatus;
    private TMP_Text _historyClock;
    private ReplayController _historyBoard;
    private BattleSummonField _historyField;
    private BattleSummonFieldView _historyView;
    private ulong _historyFrame;
    private ulong _historyEnd;

    /// <summary><paramref name="play"/> 왼쪽에 지난 대전 기록을 여는 버튼을 배치한다.</summary>
    private void BuildReplayButton(RectTransform play)
    {
        Button entry = CardButton(play.parent, "BattleHistory", "리플레이", new Rect(), 23, Mint);
        RectTransform rect = (RectTransform)entry.transform;
        rect.anchorMin = play.anchorMin;
        rect.anchorMax = play.anchorMax;
        rect.pivot = play.pivot;
        rect.sizeDelta = new Vector2(134f, 66f);
        rect.anchoredPosition = play.anchoredPosition + Vector2.left * (play.rect.width * .5f + 78f);
        _historyMainInput = play.parent.GetComponent<CanvasGroup>();
        if (_historyMainInput == null)
        {
            _historyMainInput = play.parent.gameObject.AddComponent<CanvasGroup>();
        }
        _historyEntry = entry.gameObject;
        entry.onClick.AddListener(OpenBattleHistory);
    }

    /// <summary>상대 방어선이 남아 있는 완주 대전을 최신순으로 읽고 목록을 연다.</summary>
    private void OpenBattleHistory()
    {
        if (_historyPanel != null || _field.IsPlacing || _target != MainPage)
        {
            return;
        }
        _historyPanel = Panel("BattleReplayHistory", _root, 0f, 0f, 1f, 1f, PageBackground);
        _historyTitle = Label(_historyPanel, "대전 리플레이", .05f, .87f, .72f, .95f, 42);
        _historyTitle.alignment = TextAlignmentOptions.MidlineLeft;
        _historyTitle.fontStyle = FontStyles.Bold;
        Button close = CardButton(_historyPanel, "CloseHistory", "닫기", new Rect(.77f, .88f, .18f, .06f), 24, Mint);
        close.onClick.AddListener(CloseBattleHistory);
        _historyMainInput.interactable = false;
        _historyMainInput.blocksRaycasts = false;
        _tabInput.interactable = false;
        close.Select();
        _field.ShowField(false);
        _historyList = Box("RecordList", _historyPanel, .035f, .14f, .965f, .84f);
        _historyStatus = Label(_historyList, "", .05f, .04f, .95f, .15f, 25);
        BuildHistoryRows();
    }

    /// <summary><paramref name="record"/>가 양쪽 방어선을 실제로 사용한 90초 완주 기록인지 확인한다.</summary>
    private static bool HasReplayField(ReplayData record)
    {
        return record != null && record.IsCompleteBattleRecord() && record.timeLimit == GameSpec.BattleDurationSeconds &&
            record.playerDefense != null && record.playerDefense.IsValid() && record.opponentDefense != null && record.opponentDefense.IsValid();
    }

    /// <summary><paramref name="record"/>의 날짜와 점수에 <paramref name="puzzleType"/>의 이름을 붙여 기록 목록에 표시한다.</summary>
    private static string HistoryTitle(ReplayData record, PuzzleType puzzleType)
    {
        string mode = puzzleType switch
        {
            PuzzleType.ThreeMatch => "3매치",
            PuzzleType.Link => "링크",
            PuzzleType.TapMatch => "탭 매치",
            _ => record.ruleAddress
        };
        if (System.DateTimeOffset.TryParse(record.recordedAt, CultureInfo.InvariantCulture, DateTimeStyles.None, out System.DateTimeOffset timestamp))
        {
            string date = timestamp.ToLocalTime().ToString("yyyy.MM.dd  HH:mm:ss", CultureInfo.InvariantCulture);
            return $"{mode}   ·   {date}   ·   내 점수 {record.finalScore:N0}";
        }
        return $"{mode}   ·   내 점수 {record.finalScore:N0}";
    }

    /// <summary>모드별 최신 기록 중 양쪽 방어선과 당시 퍼즐을 복원할 수 있는 경기를 최신순으로 표시한다.</summary>
    private void BuildHistoryRows()
    {
        if (!ReplayStorage.TryLoadLatest(out ReplayData[] records))
        {
            _historyStatus.text = "기록을 읽지 못했습니다";
            return;
        }
        int row = 0;
        foreach (ReplayData record in records)
        {
            if (!HasReplayField(record) || !LobbyMain.TryRestoreBattleSpec(record, out GameSpec spec))
            {
                continue;
            }
            string title = HistoryTitle(record, spec.rule.puzzleType);
            float top = .98f - row * .175f;
            Button button = CardButton(_historyList, "Record" + row, title, new Rect(.02f, top - .14f, .96f, .14f), 28, Pearl);
            button.onClick.AddListener(() => PlayHistoryRow(record, spec));
            row++;
        }
        if (row == 0)
        {
            _historyStatus.text = "상대 전장이 기록된 대전이 없습니다";
        }
    }

    /// <summary>선택한 <paramref name="record"/>의 입력을 <paramref name="spec"/>으로 재생해 당시 상대 전장에 연결한다.</summary>
    private void PlayHistoryRow(ReplayData record, GameSpec spec)
    {
        _historyPlayback = Box("OpponentPlayback", _historyPanel, .02f, .07f, .98f, .85f);
        _historyBoard = _historyPlayback.gameObject.AddComponent<ReplayController>();
        _historyBoard.Initialize(record, spec);
        if (!_historyBoard.IsInitialized)
        {
            StopHistoryPlayback();
            _historyStatus.text = "퍼즐 입력을 재생할 수 없습니다";
            return;
        }
        _historyList.gameObject.SetActive(false);
        _historyTitle.text = "상대 방어 리플레이";
        _historyClock = Label(_historyPlayback, "", .05f, .75f, .95f, .84f, 28);
        RectTransform fieldHost = Box("OpponentFieldArea", _historyPlayback, .01f, .22f, .99f, .72f);
        _historyField = BattleSummonField.ReplayOpponent(record, _historyBoard.Objective);
        _historyView = new BattleSummonFieldView(fieldHost, _historyClock, _historyField, false);
        _historyFrame = 0;
        _historyEnd = record.frameCount;
        ShowHistoryTime();
        Button back = CardButton(_historyPlayback, "BackToRecords", "기록 목록", new Rect(.30f, .08f, .4f, .083f), 25, Mint);
        back.onClick.AddListener(ReturnToHistoryList);
    }

    /// <summary>재생 전용 퍼즐과 상대 전장을 같은 논리 틱으로 진행한다.</summary>
    private void FixedUpdate()
    {
        if (_historyField == null || _historyFrame >= _historyEnd || (Main.Instance != null && Main.Instance.IsAppInactive))
        {
            return;
        }
        _historyBoard.AdvanceFrame();
        _historyField.AdvanceAfterBoardTick(_historyFrame);
        _historyFrame++;
        if (_historyFrame == _historyEnd)
        {
            _historyClock.text = _historyBoard.HasValidResult ? $"재생 완료   ·   생존 {_historyField.Monsters.Count}마리   ·   처치 {_historyField.DefeatedCount}마리" : "기록과 재생 결과가 일치하지 않습니다";
        }
        else if (_historyFrame % GameSpec.LogicFramesPerSecond == 0)
        {
            ShowHistoryTime();
        }
    }

    /// <summary>지난 논리 틱으로 경과한 시간과 전체 재생 시간을 표시한다.</summary>
    private void ShowHistoryTime()
    {
        int seconds = (int)(_historyFrame / GameSpec.LogicFramesPerSecond);
        int duration = (int)(_historyEnd / GameSpec.LogicFramesPerSecond);
        _historyClock.text = $"{seconds / 60}:{seconds % 60:00} / {duration / 60}:{duration % 60:00}";
    }

    /// <summary>현재 재생을 정리하고 모드별 최신 기록 목록으로 돌아간다.</summary>
    private void ReturnToHistoryList()
    {
        StopHistoryPlayback();
        _historyTitle.text = "대전 리플레이";
        _historyList.gameObject.SetActive(true);
        _historyStatus.text = string.Empty;
    }

    /// <summary>상대 전장의 연출과 퍼즐 기록 재생 객체를 함께 정리한다.</summary>
    private void StopHistoryPlayback()
    {
        _historyField = null;
        _historyBoard = null;
        if (_historyView != null)
        {
            _historyView.Dispose();
            _historyView = null;
        }
        if (_historyPlayback != null)
        {
            _historyPlayback.gameObject.SetActive(false);
            Destroy(_historyPlayback.gameObject);
            _historyPlayback = null;
        }
    }

    /// <summary>기록 화면을 닫고 로비 방어 전장의 표시와 조작을 복구한다.</summary>
    private void CloseBattleHistory()
    {
        StopHistoryPlayback();
        _historyPanel.gameObject.SetActive(false);
        Destroy(_historyPanel.gameObject);
        _historyPanel = null;
        _historyMainInput.interactable = true;
        _historyMainInput.blocksRaycasts = true;
        _tabInput.interactable = true;
        _field.ShowField(true);
        _historyEntry.GetComponent<Button>().Select();
    }
}
