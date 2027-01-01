using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// タイトルで題名が現れ、自動の自機に左から倒されるまでの時間割。見せることは TitleShow が受け持つ。
    /// 時刻は、1周の始まりからの秒数。仕様: docs/core/05-presentation.md「タイトル」
    /// </summary>
    public sealed class TitleTimeline
    {
        // モールス符号の決まりの長さ。短点1つ分を1とする
        private const float DotBeats = 1;
        private const float DashBeats = 3;
        private const float SymbolGapBeats = 1;

        /// <summary>文字と文字の間。この間に、次の文字の下へ動く</summary>
        private const float LetterGapBeats = 3;

        // 数値を極端にしても、撃つ順番が入れ替わらないようにする
        private const float ShortestBeat = 0.01f;

        private readonly List<TitleShot> _shots = new();
        private readonly List<float> _leavesAt = new();
        private readonly float _moveTime;

        /// <summary>flightTime は、弾が自機から文字に着くまでの時間</summary>
        public TitleTimeline(string word, GameTuning tuning, float flightTime)
        {
            AppearsAt = tuning.TitlePause;
            FormedAt = AppearsAt + tuning.BossChangeTime;
            var codes = word.Select(letter => MorseCode.TryGet(letter, out var code) ? code : throw new ArgumentOutOfRangeException(nameof(word), letter, "符号表にない文字")).ToArray();

            // 弾は音の出だしで撃つため、最後の1打の長さは入れない
            var beats = codes.Sum(code => LetterGapBeats + code.Sum(Beats) + (SymbolGapBeats * (code.Count - 1))) - Beats(codes[^1][^1]);
            var beat = Mathf.Max(ShortestBeat, (tuning.TitleDefeatTime - FormedAt - flightTime) / beats);
            _moveTime = LetterGapBeats * beat;
            var time = FormedAt;
            for (var i = 0; i < word.Length; i++)
            {
                var code = codes[i];
                _leavesAt.Add(time);
                time += _moveTime;
                for (var j = 0; j < code.Count; j++)
                {
                    var isLast = j == code.Count - 1;
                    _shots.Add(new TitleShot(i, code[j], time, time + flightTime, isLast));
                    time += (Beats(code[j]) + (isLast ? 0 : SymbolGapBeats)) * beat;
                }
            }

            DownAt = _shots[^1].HitAt;

            // 復活までの時間には、次の周の始まりの間も含める
            EndsAt = DownAt + Mathf.Max(0, tuning.TitleRestTime - AppearsAt);
        }

        /// <summary>題名が輪になって現れ始める時刻</summary>
        public float AppearsAt { get; }

        /// <summary>題名の並びに収まり、自機が撃ち始める時刻</summary>
        public float FormedAt { get; }

        /// <summary>最後の弾が着き、すべての文字が散る時刻</summary>
        public float DownAt { get; }

        /// <summary>1周の終わり</summary>
        public float EndsAt { get; }

        /// <summary>撃つ順に並んだ弾</summary>
        public IReadOnlyList<TitleShot> Shots => _shots;

        private static float Beats(MorseSymbol symbol)
        {
            return symbol == MorseSymbol.Dot ? DotBeats : DashBeats;
        }

        /// <summary>題名が現れる動きの進み具合(0〜1)</summary>
        public float Formation(float time)
        {
            return Mathf.InverseLerp(AppearsAt, FormedAt, time);
        }

        /// <summary>自機が何番目の文字の下にいるか。文字の間では小数になる。撃っていない間に、中央を通って先頭へ戻る。</summary>
        public float Aim(float time)
        {
            var last = _leavesAt.Count - 1;
            var middle = last / 2f;
            if (time < FormedAt)
            {
                return Mathf.SmoothStep(middle, 0, time / FormedAt);
            }

            if (time >= DownAt)
            {
                return Mathf.SmoothStep(last, middle, Mathf.InverseLerp(DownAt, EndsAt, time));
            }

            var letter = _leavesAt.FindLastIndex(leaves => leaves <= time);
            return Mathf.SmoothStep(Mathf.Max(0, letter - 1), letter, (time - _leavesAt[letter]) / _moveTime);
        }
    }

    /// <summary>タイトルの自動の自機が撃つ1発</summary>
    public readonly struct TitleShot
    {
        public TitleShot(int letter, MorseSymbol symbol, float firedAt, float hitAt, bool isLast)
        {
            Letter = letter;
            Symbol = symbol;
            FiredAt = firedAt;
            HitAt = hitAt;
            IsLast = isLast;
        }

        /// <summary>狙う文字の番号</summary>
        public int Letter { get; }

        public MorseSymbol Symbol { get; }

        public float FiredAt { get; }

        public float HitAt { get; }

        /// <summary>その文字の最後の1打なら true。着くと、文字が倒れる。</summary>
        public bool IsLast { get; }
    }
}
