using System;
using System.Collections.Generic;

namespace Puzzle.Core
{
    /// <summary>반대편의 매칭으로 소환한 정찰병을 경기 시작 배치의 경로로 이동시킨다.</summary>
    internal sealed class BattleSummonField
    {
        internal const int StopFrame = (GameSpec.BattleDurationSeconds - 5) * GameSpec.LogicFramesPerSecond;

        /// <summary>정찰병 한 마리의 소환 틱, 현재 칸과 다음 걸음 시각을 보관한다.</summary>
        internal readonly struct Monster
        {
            public readonly ulong SpawnFrame;
            public readonly int Cell;
            public readonly ulong NextStepFrame;

            /// <summary><paramref name="spawnFrame"/>에 소환된 정찰병의 <paramref name="cell"/>과 <paramref name="nextStepFrame"/>을 기록한다.</summary>
            public Monster(ulong spawnFrame, int cell, ulong nextStepFrame)
            {
                SpawnFrame = spawnFrame;
                Cell = cell;
                NextStepFrame = nextStepFrame;
            }
        }

        private readonly ObjectiveManager _attacker;
        private readonly List<Monster> _monsters = new List<Monster>();
        private readonly ulong _stepFrames;
        private readonly int[] _nextCells;
        private readonly int[] _cellCounts;
        internal BattleDefenseSnapshot Defense { get; }
        internal IReadOnlyList<Monster> Monsters => _monsters;
        internal IReadOnlyList<int> CellCounts => _cellCounts;
        internal int OccupancyVersion { get; private set; }

        /// <summary><paramref name="attacker"/>가 <paramref name="defense"/>에 보낸 정찰병이 <paramref name="stepFrames"/>틱마다 걸을 경로를 준비한다.</summary>
        internal BattleSummonField(BattleDefenseSnapshot defense, ObjectiveManager attacker, int stepFrames)
        {
            if (stepFrames < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepFrames), "이동 간격은 1틱 이상이어야 합니다.");
            }
            Defense = defense;
            _attacker = attacker;
            _stepFrames = (ulong)stepFrames;
            _nextCells = BuildRoute(defense);
            _cellCounts = new int[_nextCells.Length];
        }

        /// <summary><paramref name="defense"/>의 고정 배치에서 트랩을 통과하고 막힌 캐릭터 앞에 멈추는 다음 칸을 구한다.</summary>
        private static int[] BuildRoute(BattleDefenseSnapshot defense)
        {
            int cellCount = defense.Width * defense.Height;
            bool[] blocked = new bool[cellCount];
            foreach (BattleDefenseSnapshot.PlacedCard card in defense.Cards)
            {
                // 저장된 트랩은 재충전 주기가 있고 캐릭터는 해당 값이 0이다.
                blocked[card.Cell] = card.RechargeSeconds == 0;
            }
            int[] distances = new int[cellCount];
            int[] nextCells = new int[cellCount];
            // 거리표를 완성한 뒤 탐색 큐를 각 칸의 다음 걸음을 저장하는 표로 재사용한다.
            DefenseGridPath.FillDistances(defense.Width, defense.Exit, distances, nextCells, cell => blocked[cell], -1);
            for (int cell = 0; cell < cellCount; cell++)
            {
                int next = DefenseGridPath.StepTowardExit(defense.Width, defense.Exit, distances, cell);
                if (next < 0 || blocked[next])
                {
                    next = cell;
                }
                else if (next == defense.Exit)
                {
                    next = defense.Entrance;
                }
                nextCells[cell] = next;
            }
            return nextCells;
        }

        /// <summary>두 보드가 <paramref name="frame"/>을 마치면 기존 정찰병을 이동시키고 85초 전의 매칭으로 새 정찰병을 소환한다.</summary>
        internal void AdvanceAfterBoardTick(ulong frame)
        {
            if (frame >= GameSpec.BattleFrameCount)
            {
                return;
            }
            for (int index = 0; index < _monsters.Count; index++)
            {
                Monster monster = _monsters[index];
                if (frame < monster.NextStepFrame)
                {
                    continue;
                }
                int next = _nextCells[monster.Cell];
                _monsters[index] = new Monster(monster.SpawnFrame, next, frame + _stepFrames);
                if (next != monster.Cell)
                {
                    _cellCounts[monster.Cell]--;
                    _cellCounts[next]++;
                    OccupancyVersion++;
                }
            }
            if (frame >= StopFrame)
            {
                return;
            }
            int total = _attacker.TotalPlayerMatches + _attacker.TotalComboMatches + _attacker.TotalCascadeMatches;
            while (_monsters.Count < total)
            {
                _monsters.Add(new Monster(frame, Defense.Entrance, frame + _stepFrames));
                _cellCounts[Defense.Entrance]++;
                OccupancyVersion++;
            }
        }
    }

    /// <summary>로비와 배틀에서 같은 4방향 거리표와 동률 우선순위로 방어선의 다음 칸을 선택한다.</summary>
    internal static class DefenseGridPath
    {
        /// <summary><paramref name="width"/>열, <paramref name="count"/>칸에서 <paramref name="cell"/>의 <paramref name="direction"/> 이웃을 찾는다.</summary>
        private static int Neighbor(int width, int count, int cell, int direction)
        {
            switch (direction)
            {
                case 0: return cell % width < width - 1 ? cell + 1 : -1;
                case 1: return cell >= width ? cell - width : -1;
                case 2: return cell < count - width ? cell + width : -1;
                default: return cell % width > 0 ? cell - 1 : -1;
            }
        }

        /// <summary><paramref name="width"/>열 전장의 <paramref name="exit"/>에서 <paramref name="queue"/>로 역탐색해 <paramref name="distances"/>를 채운다.
        /// <paramref name="blocksCell"/>의 캐릭터와 배치 미리보기 칸 <paramref name="extraBlocked"/>를 우회한다.</summary>
        internal static void FillDistances(int width, int exit, int[] distances, int[] queue, Predicate<int> blocksCell, int extraBlocked)
        {
            Array.Fill(distances, -1);
            distances[exit] = 0;
            queue[0] = exit;
            int tail = 1;
            for (int head = 0; head < tail; head++)
            {
                int cell = queue[head];
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = Neighbor(width, distances.Length, cell, direction);
                    if (next >= 0 && distances[next] < 0 && next != extraBlocked && !blocksCell(next))
                    {
                        distances[next] = distances[cell] + 1;
                        queue[tail++] = next;
                    }
                }
            }
        }

        /// <summary><paramref name="width"/>열의 <paramref name="distances"/>에서 <paramref name="cell"/>보다 출구에 한 칸 가까운 이웃을 고른다.</summary>
        internal static int Next(int width, int[] distances, int cell)
        {
            for (int direction = 0; direction < 4; direction++)
            {
                int next = Neighbor(width, distances.Length, cell, direction);
                if (next >= 0 && distances[cell] > 0 && distances[next] == distances[cell] - 1)
                {
                    return next;
                }
            }
            return -1;
        }

        /// <summary><paramref name="width"/>열 전장에서 <paramref name="cell"/>은 <paramref name="distances"/>를 따르고, 고립되면 <paramref name="exit"/> 열부터 접근한다.</summary>
        internal static int StepTowardExit(int width, int exit, int[] distances, int cell)
        {
            if (distances[cell] >= 0)
            {
                return Next(width, distances, cell);
            }
            int columnOffset = exit % width - cell % width;
            if (columnOffset != 0)
            {
                return cell + Math.Sign(columnOffset);
            }
            return cell < exit ? cell + width : cell - width;
        }
    }
}
