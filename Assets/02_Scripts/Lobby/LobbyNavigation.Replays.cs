using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Puzzle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 메인에서 지난 대전을 고르고 당시 상대 방어선의 전투를 재생한다.</summary>
internal sealed partial class LobbyNavigation
{
    private const int HistoryPageSize = 4;
    private readonly List<string> _historyPaths = new List<string>();
    private readonly List<string> _historyTitles = new List<string>();
    private readonly Button[] _historyRows = new Button[HistoryPageSize];
    private string[] _historyFiles;
    private int _unreadHistoryIndex;
    private GameObject _historyEntry;
    private CanvasGroup _historyMainInput;
    private RectTransform _historyPanel;
    private RectTransform _historyList;
    private RectTransform _historyPlayback;
    private TMP_Text _historyTitle;
    private TMP_Text _historyPageLabel;
    private TMP_Text _historyClock;
    private Button _historyPrevious;
    private Button _historyNext;
    private int _historyPage;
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
        _historyPageLabel = Label(_historyList, "", .18f, .04f, .82f, .15f, 25);
        _historyPrevious = CardButton(_historyList, "PreviousRecords", "이전", new Rect(.02f, .05f, .19f, .09f), 24, Mint);
        _historyPrevious.onClick.AddListener(PreviousHistoryPage);
        _historyNext = CardButton(_historyList, "NextRecords", "다음", new Rect(.79f, .05f, .19f, .09f), 24, Mint);
        _historyNext.onClick.AddListener(NextHistoryPage);
        for (int index = 0; index < HistoryPageSize; index++)
        {
            int row = index;
            float top = .98f - index * .175f;
            _historyRows[index] = CardButton(_historyList, "Record" + index, "", new Rect(.02f, top - .14f, .96f, .14f), 28, Pearl);
            _historyRows[index].onClick.AddListener(() => PlayHistoryRow(row));
        }
        _historyPage = 0;
        _historyPaths.Clear();
        _historyTitles.Clear();
        bool readable = LobbyMain.TryGetReplayFiles(out _historyFiles);
        _unreadHistoryIndex = _historyFiles.Length - 1;
        RefreshHistoryPage();
        if (!readable)
        {
            _historyPageLabel.text = "기록을 읽지 못했습니다";
        }
    }

    /// <summary><paramref name="record"/>가 양쪽 방어선을 실제로 사용한 90초 완주 기록인지 확인한다.</summary>
    private static bool HasReplayField(ReplayData record)
    {
        return record != null && record.IsCompleteBattleRecord() && record.timeLimit == GameSpec.BattleDurationSeconds &&
            record.playerDefense != null && record.playerDefense.IsValid() && record.opponentDefense != null && record.opponentDefense.IsValid();
    }

    /// <summary><paramref name="record"/>의 날짜와 점수를 목록에 표시하고 날짜를 읽지 못하면 <paramref name="path"/>의 파일명을 쓴다.</summary>
    private static string HistoryTitle(ReplayData record, string path)
    {
        string date = Path.GetFileNameWithoutExtension(path);
        if (System.DateTimeOffset.TryParse(record.recordedAt, CultureInfo.InvariantCulture, DateTimeStyles.None, out System.DateTimeOffset timestamp))
        {
            date = timestamp.ToLocalTime().ToString("yyyy.MM.dd  HH:mm:ss", CultureInfo.InvariantCulture);
        }
        return $"{date}   ·   내 점수 {record.finalScore:N0}";
    }

    /// <summary>이전 기록 목록 페이지를 표시한다.</summary>
    private void PreviousHistoryPage()
    {
        _historyPage--;
        RefreshHistoryPage();
    }

    /// <summary>다음 기록 목록 페이지를 표시한다.</summary>
    private void NextHistoryPage()
    {
        _historyPage++;
        RefreshHistoryPage();
    }

    /// <summary>현재 페이지의 대전 날짜·점수와 이동 가능한 방향을 표시한다.</summary>
    private void RefreshHistoryPage()
    {
        // 날짜순 파일에서 이번 페이지와 다음 페이지의 존재를 확인할 만큼만 읽는다.
        int nextPageStart = (_historyPage + 1) * HistoryPageSize;
        while (_historyPaths.Count <= nextPageStart && _unreadHistoryIndex >= 0)
        {
            string path = _historyFiles[_unreadHistoryIndex--];
            ReplayData record = ReplayStorage.Load(path);
            if (HasReplayField(record))
            {
                _historyPaths.Add(path);
                _historyTitles.Add(HistoryTitle(record, path));
            }
        }
        for (int row = 0; row < _historyRows.Length; row++)
        {
            int index = _historyPage * HistoryPageSize + row;
            Button button = _historyRows[row];
            bool occupied = index < _historyPaths.Count;
            button.gameObject.SetActive(occupied);
            if (occupied)
            {
                button.GetComponentInChildren<TMP_Text>().text = _historyTitles[index];
            }
        }
        bool hasNext = _historyPaths.Count > nextPageStart;
        _historyPrevious.gameObject.SetActive(_historyPage > 0 || hasNext);
        _historyNext.gameObject.SetActive(_historyPage > 0 || hasNext);
        _historyPrevious.interactable = _historyPage > 0;
        _historyNext.interactable = hasNext;
        _historyPageLabel.text = _historyPaths.Count == 0 ? "상대 전장이 기록된 대전이 없습니다" : $"{_historyPage + 1}페이지";
    }

    /// <summary><paramref name="row"/>에서 선택한 경기의 퍼즐 입력을 별도 보드에서 재생해 상대 전장에 연결한다.</summary>
    private void PlayHistoryRow(int row)
    {
        int index = _historyPage * HistoryPageSize + row;
        ReplayData record = ReplayStorage.Load(_historyPaths[index]);
        if (!HasReplayField(record) || !StageInjection.TryBuildRuleSpec(record.ruleAddress, GameMode.Battle, out GameSpec spec) ||
            (!string.IsNullOrEmpty(record.ruleFingerprint) && record.ruleFingerprint != spec.RuleFingerprint) ||
            !StageInjection.TryResolveStage(record.stageAddress, record.stageJson, out spec.stageData))
        {
            _historyPageLabel.text = "기록의 규칙이나 전장을 복원할 수 없습니다";
            return;
        }
        _historyPlayback = Box("OpponentPlayback", _historyPanel, .02f, .07f, .98f, .85f);
        _historyBoard = _historyPlayback.gameObject.AddComponent<ReplayController>();
        _historyBoard.Initialize(record, spec);
        if (!_historyBoard.IsInitialized)
        {
            StopHistoryPlayback();
            _historyPageLabel.text = "퍼즐 입력을 재생할 수 없습니다";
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

    /// <summary>현재 재생을 정리하고 고르던 기록 페이지로 돌아간다.</summary>
    private void ReturnToHistoryList()
    {
        StopHistoryPlayback();
        _historyTitle.text = "대전 리플레이";
        _historyList.gameObject.SetActive(true);
        RefreshHistoryPage();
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
        _historyFiles = null;
        _historyPaths.Clear();
        _historyTitles.Clear();
        _historyMainInput.interactable = true;
        _historyMainInput.blocksRaycasts = true;
        _tabInput.interactable = true;
        _field.ShowField(true);
        _historyEntry.GetComponent<Button>().Select();
    }
}
