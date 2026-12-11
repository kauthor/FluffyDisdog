using System.Collections.Generic;
using FluffyDisdog.Data.RelicData;
using UnityEngine;

namespace FluffyDisdog
{
    /// <summary>
    /// 스테이지 클리어 정산 목록의 항목 종류.
    /// </summary>
    public enum StageGoldSource
    {
        StageClear = 0,   // 아무 보정 없는 기본 클리어 골드 (점수 / 100)
        Relic = 1,        // 유물 효과로 얻은 골드. SourceId = RelicName
        Card = 2,         // 카드(태그·추가 옵션)로 얻은 골드. SourceId = ToolType
        PerfectBonus = 3, // 퍼펙트 클리어 시 앞 항목 합계에 x1.5 (표시 값은 늘어난 만큼)
    }

    public struct StageGoldRow
    {
        public StageGoldSource Source;
        public int SourceId;
        public int Amount;

        public StageGoldRow(StageGoldSource source, int sourceId, int amount)
        {
            Source = source;
            SourceId = sourceId;
            Amount = amount;
        }
    }

    /// <summary>
    /// 스테이지 중에 얻은 골드를 출처별로 모아 두었다가, 클리어 시 정산 목록으로 만든다.
    /// 스테이지 중 골드는 바로 지갑에 넣지 않고 여기 기록만 한다. (클리어 정산 팝업에서 한 번에 지급)
    /// </summary>
    public class StageGoldLedger
    {
        public const float PerfectMultiplier = 1.5f;

        private readonly List<StageGoldRow> gains = new List<StageGoldRow>();

        public void Reset() => gains.Clear();

        public void Add(StageGoldSource source, int sourceId, int amount)
        {
            if (amount <= 0)
                return;
            gains.Add(new StageGoldRow(source, sourceId, amount));
        }

        /// <summary>
        /// 정산 목록을 만든다. 순서: 기본 클리어 → 유물(먼저 얻은 유물부터) → 카드(먼저 얻은 순) → 퍼펙트 보너스.
        /// 같은 출처는 한 줄로 합친다.
        /// </summary>
        public List<StageGoldRow> BuildReport(int baseClearGold, bool perfect, IReadOnlyList<RelicName> relicOrder)
        {
            var report = new List<StageGoldRow>();
            report.Add(new StageGoldRow(StageGoldSource.StageClear, 0, Mathf.Max(0, baseClearGold)));

            // 유물: 보유 순서(왼쪽 = 먼저 얻은 유물)대로. 보유 목록에 없는 유물(도중에 잃은 경우)은 뒤에 얻은 순으로.
            var relicSums = Sum(StageGoldSource.Relic, out var relicGainOrder);
            if (relicOrder != null)
            {
                foreach (var relic in relicOrder)
                {
                    int id = (int)relic;
                    if (relicSums.TryGetValue(id, out var amount))
                    {
                        report.Add(new StageGoldRow(StageGoldSource.Relic, id, amount));
                        relicSums.Remove(id);
                    }
                }
            }
            foreach (var id in relicGainOrder)
            {
                if (relicSums.TryGetValue(id, out var amount))
                    report.Add(new StageGoldRow(StageGoldSource.Relic, id, amount));
            }

            var cardSums = Sum(StageGoldSource.Card, out var cardGainOrder);
            foreach (var id in cardGainOrder)
                report.Add(new StageGoldRow(StageGoldSource.Card, id, cardSums[id]));

            if (perfect)
            {
                int subtotal = 0;
                foreach (var row in report)
                    subtotal += row.Amount;
                int bonus = Mathf.RoundToInt(subtotal * (PerfectMultiplier - 1f));
                report.Add(new StageGoldRow(StageGoldSource.PerfectBonus, 0, bonus));
            }

            return report;
        }

        public static int Total(List<StageGoldRow> report)
        {
            int sum = 0;
            if (report == null)
                return 0;
            foreach (var row in report)
                sum += row.Amount;
            return sum;
        }

        private Dictionary<int, int> Sum(StageGoldSource source, out List<int> firstGainOrder)
        {
            var sums = new Dictionary<int, int>();
            firstGainOrder = new List<int>();
            foreach (var gain in gains)
            {
                if (gain.Source != source)
                    continue;
                if (sums.ContainsKey(gain.SourceId))
                    sums[gain.SourceId] += gain.Amount;
                else
                {
                    sums.Add(gain.SourceId, gain.Amount);
                    firstGainOrder.Add(gain.SourceId);
                }
            }
            return sums;
        }
    }
}
