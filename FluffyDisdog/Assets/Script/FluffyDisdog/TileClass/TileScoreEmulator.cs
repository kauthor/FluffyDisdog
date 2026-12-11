using System.Collections.Generic;
using FluffyDisdog;
using FluffyDisdog.Data;
using Script.FluffyDisdog.Managers;

namespace Script.FluffyDisdog.TileClass
{
    /// <summary>
    /// 점수 정보표 타일 탭의 항목. (기획: 땅부수기2026 ch2 3~4p)
    /// </summary>
    public enum TileScoreType
    {
        Normal = 0,        // 일반 파괴
        Crack = 1,         // 균열: 파괴(기본) 점수와 연동, 후 균열 전용 유물 적용
        Afterimage = 2,    // 잔상: 기본 0 x 0
        Effect = 3,   // 연소 파괴: 기본 0 x 1
        //ShockEffect = 4,   // 감전 효과: (파괴 점수 x 파괴 배율 x 0.1), 후 감전 유물 적용
        //ShockDestroy = 5,  // 감전 파괴: (파괴 점수 x 파괴 배율) x -1
        //FreezeDestroy = 6, // 빙결 파괴: 파괴(기본) 점수와 연동, 후 빙결 유물 적용
    }

    /// <summary>
    /// 점수 정보표 한 줄의 값. 표시: Base x Multi (+ Flat)
    /// </summary>
    public struct ScoreRowValue
    {
        public float Base;
        public float Multi;
        /// <summary>곱한 뒤 더해지는 고정 점수 (기름 유물, 균열 강화 유물 등)</summary>
        public int Flat;
        /// <summary>false면 아직 게임에 없는 항목. 0 x 0으로 표시한다.</summary>
        public bool Implemented;

        public ScoreRowValue(float baseScore, float multi, int flat, bool implemented)
        {
            Base = baseScore;
            Multi = multi;
            Flat = flat;
            Implemented = implemented;
        }

        public static ScoreRowValue NotImplemented => new ScoreRowValue(0f, 0f, 0, false);
    }

    /// <summary>
    /// 점수 표 (발라트로 족보 방식).
    /// 타일 1칸 파괴 점수 = (파괴 기본 점수 x 파괴 배율) + Σ(카드 태그별 점수 x 태그 배율) + 고정 점수
    /// - 파괴(기본) 행: 100 x RuntimeStat.ScoreMultiplier (기존 계산식 그대로)
    /// - 태그 행: TagData의 Score_Base x Score_Multi (+ 유물 보정). 테이블 기본값이 0이라 지금 점수는 기존과 같다.
    /// 스테이지마다 새로 만든다. 유물은 InitCommandData에서 보정을 등록한다.
    /// </summary>
    public class TileScoreEmulator
    {
        /// <summary>점수 정보표 태그 탭의 '파괴(기본)' 행 키. 실제 TagData id는 1부터.</summary>
        public const int DestroyTag = 0;
        public const float DestroyBaseScore = 100f;

        private readonly Dictionary<int, float> tagBaseAdd = new Dictionary<int, float>();
        private readonly Dictionary<int, float> tagMultiAdd = new Dictionary<int, float>();
        private readonly Dictionary<TileScoreType, int> tileFlatAdd = new Dictionary<TileScoreType, int>();

        #region 유물 등 보정 등록

        public void AddTagModifier(int tag, float addBase, float addMulti)
        {
            Add(tagBaseAdd, tag, addBase);
            Add(tagMultiAdd, tag, addMulti);
        }

        /// <summary>
        /// 특정 타일 상태를 파괴할 때 더해지는 고정 점수 (예: 균열 강화 유물). 표시용.
        /// 실제 가산은 각 유물이 이벤트에서 처리한다.
        /// </summary>
        public void AddTileFlatBonus(TileScoreType type, int flat)
        {
            if (!tileFlatAdd.TryAdd(type, flat))
                tileFlatAdd[type] += flat;
        }

        #endregion

        #region 표시용 값

        public ScoreRowValue GetDestroyRow()
        {
            var stat = PlayerManager.I.RuntimeStat;
            return new ScoreRowValue(DestroyBaseScore, stat.ScoreMultiplier, stat.ScoreAdd, true);
        }

        public ScoreRowValue GetTagRow(int tag)
        {
            if (tag == DestroyTag)
                return GetDestroyRow();

            var data = ExcelManager.I.GetTagData(tag);
            float b = (data != null ? data.scoreBase : 0) + tagBaseAdd.GetValueOrDefault(tag, 0f);
            float m = (data != null ? data.scoreMulti : 0f) + tagMultiAdd.GetValueOrDefault(tag, 0f);
            return new ScoreRowValue(b, m, 0, true);
        }

        public ScoreRowValue GetTileRow(TileScoreType type)
        {
            var destroy = GetDestroyRow();
            int flat = destroy.Flat + tileFlatAdd.GetValueOrDefault(type, 0);

            switch (type)
            {
                case TileScoreType.Normal:
                    return new ScoreRowValue(destroy.Base, destroy.Multi, flat, true);
                case TileScoreType.Crack:
                    return new ScoreRowValue(destroy.Base, destroy.Multi, flat, true);
                case TileScoreType.Afterimage:
                    // 잔상 상태가 아직 게임에 없음. 구현되면 기획값(0 x 0)으로 implemented를 켠다.
                    return ScoreRowValue.NotImplemented;
                default:
                    // 연소·감전·빙결: 아직 게임에 없음.
                    // 구현 시 기획값: 연소 0 x 1 / 감전 효과 (파괴 x 배율 x 0.1) / 감전 파괴 (파괴 x 배율) x -1 / 빙결 = 파괴 연동
                    return ScoreRowValue.NotImplemented;
            }
        }

        public static IEnumerable<TileScoreType> AllTileTypes
        {
            get
            {
                yield return TileScoreType.Normal;
                yield return TileScoreType.Crack;
                yield return TileScoreType.Afterimage;
                yield return TileScoreType.Effect;
                //yield return TileScoreType.BurnDestroy;
                //yield return TileScoreType.ShockDestroy;
                //yield return TileScoreType.ShockEffect;
                //yield return TileScoreType.FreezeDestroy;
            }
        }

        #endregion

        #region 실제 점수 계산

        /// <summary>
        /// 타일 1칸 파괴 점수.
        /// 태그 행이 모두 0 x 0이면 기존 식 (int)(100 x (배율 + 추가배율)) + 고정 + 추가고정 과 같은 값이 나온다.
        /// </summary>
        public int CalculateDestroyScore(TileEmulatorOptionParam param, ToolType card)
        {
            var stat = PlayerManager.I.RuntimeStat;

            float destroyPart = DestroyBaseScore * (stat.ScoreMultiplier + param.addedScoreMulti);
            float tagPart = 0f;

            if (card != ToolType.None && ExcelManager.I.TryGetToolData(card, out var toolData) && toolData != null)
            {
                uint bits = (uint)toolData.tag;
                for (int i = 0; bits > 0; i++, bits >>= 1)
                {
                    if ((bits & 1u) == 0)
                        continue;
                    var row = GetTagRow(i + 1); // TagData id = 비트 위치 + 1
                    tagPart += row.Base * row.Multi;
                }
            }

            int score = (int)(destroyPart + tagPart);
            score += stat.ScoreAdd + param.addedScoreAbs;
            return score;
        }

        #endregion

        private static void Add(Dictionary<int, float> dic, int key, float value)
        {
            if (value == 0f)
                return;
            if (!dic.TryAdd(key, value))
                dic[key] += value;
        }
    }
}
