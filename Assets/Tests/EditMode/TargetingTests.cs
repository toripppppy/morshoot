using System;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class TargetingTests
    {
        private const double Range = 10;
        private const MorseSymbol Dot = MorseSymbol.Dot;
        private const MorseSymbol Dash = MorseSymbol.Dash;

        [Test]
        public void 射程内で一番近い標的を並び順によらず選ぶ()
        {
            var (near, far) = (Letter('S'), Letter('O'));
            var targeting = new Targeting(Range);

            targeting.UpdateCandidates(new[] { At(far, 8), At(near, 3) });
            Assert.That(targeting.Current, Is.SameAs(near));

            targeting.UpdateCandidates(new[] { At(near, 3), At(far, 8) });
            Assert.That(targeting.Current, Is.SameAs(near));
        }

        [TestCase(10, true)]
        [TestCase(10.001, false)]
        public void 射程ちょうどまでを射程内とする(double distance, bool selected)
        {
            var targeting = new Targeting(Range);
            targeting.UpdateCandidates(new[] { At(Letter('S'), distance) });

            Assert.That(targeting.Current != null, Is.EqualTo(selected));
        }

        [Test]
        public void 打ち始める前はより近い標的に切り替わる()
        {
            var (first, second) = (Letter('S'), Letter('O'));
            var targeting = new Targeting(Range);
            targeting.UpdateCandidates(new[] { At(first, 5), At(second, 8) });
            targeting.UpdateCandidates(new[] { At(first, 5), At(second, 2) });

            Assert.That(targeting.IsLocked, Is.False);
            Assert.That(targeting.Current, Is.SameAs(second));
        }

        [Test]
        public void 打ち始めると別の標的が近づいても変わらない()
        {
            var (first, second) = (Letter('S'), Letter('O'));
            var targeting = new Targeting(Range);
            targeting.UpdateCandidates(new[] { At(first, 5), At(second, 8) });
            targeting.Strike(Dot);
            targeting.UpdateCandidates(new[] { At(first, 5), At(second, 1) });

            Assert.That(targeting.IsLocked, Is.True);
            Assert.That(targeting.Current, Is.SameAs(first));
            Assert.That(first.Progress, Is.EqualTo(1));
        }

        [Test]
        public void 撃破すると着弾を待たずに次の標的を狙う()
        {
            var (first, second) = (Letter('E'), Letter('T'));
            var targeting = new Targeting(Range);
            targeting.UpdateCandidates(new[] { At(first, 2), At(second, 5) });

            Assert.That(targeting.Strike(Dot), Is.EqualTo((first, StrikeResult.Defeated)));
            Assert.That(targeting.IsLocked, Is.False);
            Assert.That(targeting.Current, Is.SameAs(second));
            Assert.That(targeting.Strike(Dash), Is.EqualTo((second, StrikeResult.Defeated)));
        }

        [Test]
        public void 誤ると固定が解けて一番近い標的を選び直す()
        {
            var (first, second) = (Letter('S'), Letter('O'));
            var targeting = new Targeting(Range);
            targeting.UpdateCandidates(new[] { At(first, 5), At(second, 8) });
            targeting.Strike(Dot);
            targeting.UpdateCandidates(new[] { At(first, 5), At(second, 1) });

            Assert.That(targeting.Strike(Dash), Is.EqualTo((first, StrikeResult.Rejected)));
            Assert.That(targeting.IsLocked, Is.False);
            Assert.That(targeting.Current, Is.SameAs(second));
        }

        [Test]
        public void 射程から出ると固定が解けて打ちかけの入力も戻る()
        {
            var target = Letter('S');
            var targeting = new Targeting(Range);
            targeting.UpdateCandidates(new[] { At(target, 9) });
            targeting.Strike(Dot);
            targeting.UpdateCandidates(new[] { At(target, 11) });

            Assert.That(targeting.IsLocked, Is.False);
            Assert.That(targeting.Current, Is.Null);
            Assert.That(target.Progress, Is.Zero);
        }

        [Test]
        public void 固定した標的が画面からなくなると別の標的を狙う()
        {
            var (first, second) = (Letter('S'), Letter('O'));
            var targeting = new Targeting(Range);
            targeting.UpdateCandidates(new[] { At(first, 2), At(second, 5) });
            targeting.Strike(Dot);
            targeting.UpdateCandidates(new[] { At(second, 5) });

            Assert.That(targeting.IsLocked, Is.False);
            Assert.That(targeting.Current, Is.SameAs(second));
        }

        [Test]
        public void 固定しない設定では標的を離れても撃つまでは打ちかけの入力が残る()
        {
            var (first, second) = (Letter('S'), Letter('O'));
            var targeting = new Targeting(Range) { CanLock = false };
            targeting.UpdateCandidates(new[] { At(first, 2) });
            targeting.Strike(Dot);
            Assert.That(targeting.IsLocked, Is.False);

            targeting.UpdateCandidates(new[] { At(second, 5) });
            Assert.That(targeting.Current, Is.SameAs(second));
            Assert.That(first.Progress, Is.EqualTo(1));
            targeting.UpdateCandidates(new[] { At(first, 2) });
            targeting.Strike(Dot);
            Assert.That(first.Progress, Is.EqualTo(2), "戻って続きを打てない");
        }

        [Test]
        public void 固定しない設定では外すか別の標的に当てると打ちかけの入力が戻る([Values] bool hitsOther)
        {
            var (first, second) = (Letter('S'), Letter('O'));
            var targeting = new Targeting(Range) { CanLock = false };
            targeting.UpdateCandidates(new[] { At(first, 2) });
            targeting.Strike(Dot);
            targeting.Strike(Dot);

            targeting.UpdateCandidates(hitsOther ? new[] { At(second, 5) } : Array.Empty<TargetCandidate>());
            targeting.Strike(Dash);
            Assert.That(first.Progress, Is.Zero);
            Assert.That(second.Progress, Is.EqualTo(hitsOther ? 1 : 0));

            // 戻って打つと最初からになり、離れた側も戻る
            targeting.UpdateCandidates(new[] { At(first, 2) });
            targeting.Strike(Dot);
            Assert.That(first.Progress, Is.EqualTo(1));
            Assert.That(second.Progress, Is.Zero);
        }

        [Test]
        public void 標的がなければ何も打たない()
        {
            Assert.That(new Targeting(Range).Strike(Dot), Is.Null);
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(double.NaN)]
        public void 射程が正の数でなければ作れない(double range)
        {
            Assert.That(() => new Targeting(range), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private static CodedTarget Letter(char letter)
        {
            Assert.That(MorseCode.TryGet(letter, out var code), Is.True);
            return new CodedTarget(code);
        }

        private static TargetCandidate At(CodedTarget target, double distance)
        {
            return new TargetCandidate(target, distance);
        }
    }
}
