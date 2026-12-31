using System;
using System.Collections.Generic;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class MorseGunTests
    {
        private const double Threshold = 0.2;
        private const double Lockout = 0.25;
        private const double Start = 100;
        private const double Margin = 0.001;

        [Test]
        public void 長短を打ち分けて標的を倒せる()
        {
            var target = Letter('A');
            var gun = Gun(target);

            gun.Press(Start);
            AssertShot(gun.Release(Start + 0.1), MorseSymbol.Dot, target, StrikeResult.Hit);

            gun.Press(Start + 0.2);
            Assert.That(gun.Tick(Start + 0.3), Is.Null);
            AssertShot(gun.Tick(Start + 0.4), MorseSymbol.Dash, target, StrikeResult.Defeated);
            Assert.That(gun.CurrentTarget, Is.Null);
        }

        [Test]
        public void 短点の誤りは離した時刻から無視が始まる()
        {
            var target = Letter('T');
            var gun = Gun(target);
            gun.Press(Start);
            AssertShot(gun.Release(Start + 0.1), MorseSymbol.Dot, target, StrikeResult.Rejected);

            gun.Press(Start + 0.1 + Lockout - Margin);
            Assert.That(gun.Release(Start + 0.4), Is.Null);

            gun.Press(Start + 0.41);
            AssertShot(gun.Release(Start + 0.7), MorseSymbol.Dash, target, StrikeResult.Defeated);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void 長点の誤りはフレームが遅れても境界に達した時刻から無視が始まる(bool releasedBeforeTick)
        {
            var target = Letter('E');
            var gun = Gun(target);
            gun.Press(Start);

            // 境界に達してから0.1秒遅れて気づいた場合
            var late = Start + Threshold + 0.1;
            var shot = releasedBeforeTick ? gun.Release(late) : gun.Tick(late);
            AssertShot(shot, MorseSymbol.Dash, target, StrikeResult.Rejected);
            gun.Release(late);

            var end = Start + Threshold + Lockout;
            gun.Press(end - Margin);
            Assert.That(gun.Release(end), Is.Null);

            gun.Press(end + Margin);
            AssertShot(gun.Release(end + 0.1), MorseSymbol.Dot, target, StrikeResult.Defeated);
        }

        [Test]
        public void 正しい1打の後はすぐ次を打てる()
        {
            var target = Letter('I');
            var gun = Gun(target);
            gun.Press(Start);
            gun.Release(Start + 0.05);
            gun.Press(Start + 0.06);

            AssertShot(gun.Release(Start + 0.1), MorseSymbol.Dot, target, StrikeResult.Defeated);
        }

        [Test]
        public void 標的がなくても弾は出て無視は始まらない()
        {
            var gun = Gun();
            gun.Press(Start);
            AssertShot(gun.Release(Start + 0.05), MorseSymbol.Dot, null, null);

            gun.Press(Start + 0.06);
            AssertShot(gun.Release(Start + 0.1), MorseSymbol.Dot, null, null);
        }

        [Test]
        public void 押している間に標的が変わると打った時点の標的に当たる()
        {
            var (first, second) = (Letter('E'), Letter('I'));
            var gun = Gun(first);
            gun.Press(Start);
            gun.UpdateCandidates(new[] { new TargetCandidate(first, 5), new TargetCandidate(second, 0.5) });

            AssertShot(gun.Release(Start + 0.1), MorseSymbol.Dot, second, StrikeResult.Hit);
        }

        [Test]
        public void 押下を取り消すと弾は出ない()
        {
            var gun = Gun(Letter('E'));
            gun.Press(Start);
            gun.CancelPress();

            Assert.That(gun.Tick(Start + 1), Is.Null);
            Assert.That(gun.Release(Start + 1), Is.Null);
        }

        [Test]
        public void 境界を変えると次に押したときから効く()
        {
            var gun = Gun();
            gun.Press(Start);
            gun.DashThreshold = Threshold / 2;
            AssertShot(gun.Release(Start + Threshold - Margin), MorseSymbol.Dot, null, null);

            gun.Press(Start + 1);
            AssertShot(gun.Release(Start + 1 + (Threshold / 2) + Margin), MorseSymbol.Dash, null, null);
        }

        [Test]
        public void 境界と無視の長さは後からでも不正な値にできない()
        {
            var gun = Gun();

            Assert.That(() => gun.DashThreshold = 0, Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => gun.ErrorLockout = -1, Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(gun.DashThreshold, Is.EqualTo(Threshold));
            Assert.That(gun.ErrorLockout, Is.EqualTo(Lockout));
        }

        [Test]
        public void 決まった符号は長短を測らず押した時刻に撃つ()
        {
            var a = Letter('A');
            var gun = Gun(a);
            AssertShot(gun.Strike(MorseSymbol.Dot, 1), MorseSymbol.Dot, a, StrikeResult.Hit);
            AssertShot(gun.Strike(MorseSymbol.Dash, 1), MorseSymbol.Dash, a, StrikeResult.Defeated);
            Assert.That(gun.Tick(100), Is.Null, "押したままと数えている");
        }

        [TestCase(MorseSymbol.Dot, 'T')]
        [TestCase(MorseSymbol.Dash, 'E')]
        public void 決まった符号でも誤った直後だけ無視する(MorseSymbol wrong, char letter)
        {
            var right = wrong == MorseSymbol.Dot ? MorseSymbol.Dash : MorseSymbol.Dot;
            var target = Letter(letter);
            var gun = Gun(target);
            AssertShot(gun.Strike(wrong, 1), wrong, target, StrikeResult.Rejected);
            Assert.That(gun.Strike(right, 1 + Lockout - 0.001), Is.Null);
            AssertShot(gun.Strike(right, 1 + Lockout), right, target, StrikeResult.Defeated);
        }

        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        public void 無視する長さが負では作れない(double lockout)
        {
            Assert.That(() => new MorseGun(Threshold, lockout, 10), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        private static CodedTarget Letter(char letter)
        {
            Assert.That(MorseCode.TryGet(letter, out var code), Is.True);
            return new CodedTarget(code);
        }

        private static MorseGun Gun(params CodedTarget[] targets)
        {
            var candidates = new List<TargetCandidate>();
            foreach (var target in targets)
            {
                candidates.Add(new TargetCandidate(target, candidates.Count + 1));
            }

            var gun = new MorseGun(Threshold, Lockout, 10);
            gun.UpdateCandidates(candidates);
            return gun;
        }

        private static void AssertShot(Shot? shot, MorseSymbol symbol, CodedTarget target, StrikeResult? result)
        {
            Assert.That(shot, Is.Not.Null);
            Assert.That(shot.Value.Symbol, Is.EqualTo(symbol));
            Assert.That(shot.Value.Target, Is.SameAs(target));
            Assert.That(shot.Value.Result, Is.EqualTo(result));
        }
    }
}
