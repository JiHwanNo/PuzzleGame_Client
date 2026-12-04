using System.Collections.Generic;

namespace Puzzle.Core
{
    /// <summary>한쪽 전장의 입구에 반대편 퍼즐의 매칭 결과로 몬스터를 소환합니다.</summary>
    internal sealed class BattleSummonField
    {
        internal const int StopFrame = (GameSpec.BattleDurationSeconds - 5) * GameSpec.LogicFramesPerSecond;

        /// <summary>독립적으로 소환된 몬스터의 논리 틱과 전장 셀을 보관합니다.</summary>
        internal readonly struct Monster
        {
            public readonly ulong SpawnFrame;
            public readonly int Cell;

            /// <summary><paramref name="frame"/>에 <paramref name="cell"/>에서 출현한 몬스터를 만듭니다.</summary>
            public Monster(ulong frame, int cell)
            {
                SpawnFrame = frame;
                Cell = cell;
            }
        }

        private readonly ObjectiveManager _attacker;
        private readonly List<Monster> _monsters = new List<Monster>();
        internal BattleDefenseSnapshot Defense { get; }
        internal IReadOnlyList<Monster> Monsters => _monsters;

        /// <summary><paramref name="defense"/> 전장에 <paramref name="attacker"/>의 매칭으로 소환하도록 연결합니다.</summary>
        internal BattleSummonField(BattleDefenseSnapshot defense, ObjectiveManager attacker)
        {
            Defense = defense;
            _attacker = attacker;
        }

        /// <summary>양쪽 보드가 <paramref name="frame"/> 처리를 마치면 이번 틱의 기본·콤보·연쇄 소환을 적용합니다.</summary>
        internal void AdvanceAfterBoardTick(ulong frame)
        {
            if (frame >= StopFrame)
            {
                return;
            }
            int total = _attacker.TotalPlayerMatches + _attacker.TotalComboMatches + _attacker.TotalCascadeMatches;
            while (_monsters.Count < total)
            {
                _monsters.Add(new Monster(frame, Defense.Entrance));
            }
        }
    }
}
