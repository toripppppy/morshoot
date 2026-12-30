using System;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class MorseKeyTests
    {
        // 境界の値は調整されるため、仕様の現在値と、別の値の両方で確かめる
        private const double Start = 1234.5;
        private const double Margin = 0.001;

        [TestCase(0.2)]
        [TestCase(0.35)]
        public void 境界の直前に離すと短点になる(double threshold)
        {
            var key = new MorseKey(threshold);
            key.Press(Start);

            Assert.That(key.Tick(Start + threshold - Margin), Is.Null);
            Assert.That(key.Release(Start + threshold - Margin), Is.EqualTo(MorseSymbol.Dot));
        }

        [TestCase(0.2)]
        [TestCase(0.35)]
        public void 押したまま境界に達した瞬間に長点になる(double threshold)
        {
            var key = new MorseKey(threshold);
            key.Press(Start);

            Assert.That(key.Tick(Start + threshold - Margin), Is.Null);
            Assert.That(key.Tick(Start + threshold), Is.EqualTo(MorseSymbol.Dash));
        }

        [Test]
        public void 押し続けても長点は1発だけで離しても何も出ない()
        {
            var key = new MorseKey(0.2);
            key.Press(Start);
            key.Tick(Start + 0.2);

            Assert.That(key.Tick(Start + 0.4), Is.Null);
            Assert.That(key.Tick(Start + 5), Is.Null);
            Assert.That(key.Release(Start + 5.1), Is.Null);
        }

        [Test]
        public void 一度離せば次を打てる()
        {
            var key = new MorseKey(0.2);
            key.Press(Start);
            key.Tick(Start + 0.2);
            key.Release(Start + 0.3);

            key.Press(Start + 0.4);
            Assert.That(key.Tick(Start + 0.5), Is.Null);
            Assert.That(key.Release(Start + 0.5), Is.EqualTo(MorseSymbol.Dot));

            key.Press(Start + 0.6);
            Assert.That(key.Tick(Start + 0.9), Is.EqualTo(MorseSymbol.Dash));
        }

        [Test]
        public void 遅いフレームでも離した時刻で短点と判定する()
        {
            var key = new MorseKey(0.2);
            key.Press(Start);

            Assert.That(key.Release(Start + 0.1), Is.EqualTo(MorseSymbol.Dot));
            Assert.That(key.Tick(Start + 0.5), Is.Null);
        }

        [TestCase(0.2)]
        [TestCase(0.45)]
        public void フレームの間に境界に達して離しても長点になる(double held)
        {
            var key = new MorseKey(0.2);
            key.Press(Start);

            Assert.That(key.Release(Start + held), Is.EqualTo(MorseSymbol.Dash));
            Assert.That(key.Tick(Start + 0.5), Is.Null);
        }

        [Test]
        public void 押していなければ何も出ない()
        {
            var key = new MorseKey(0.2);

            Assert.That(key.Tick(Start), Is.Null);
            Assert.That(key.Release(Start), Is.Null);
        }

        [Test]
        public void 押している間に重ねて押しても最初の時刻で測る()
        {
            var key = new MorseKey(0.2);
            key.Press(Start);
            key.Press(Start + 0.15);

            Assert.That(key.Tick(Start + 0.2), Is.EqualTo(MorseSymbol.Dash));
        }

        [Test]
        public void 長点が出た後に重ねて押しても離すまで次は出ない()
        {
            var key = new MorseKey(0.2);
            key.Press(Start);
            key.Tick(Start + 0.2);
            key.Press(Start + 0.3);

            Assert.That(key.Tick(Start + 1), Is.Null);
            Assert.That(key.Release(Start + 1.1), Is.Null);
        }

        [Test]
        public void 取り消すと何も打たれず次を打てる()
        {
            var key = new MorseKey(0.2);
            key.Press(Start);
            key.Cancel();

            Assert.That(key.Tick(Start + 1), Is.Null);
            Assert.That(key.Release(Start + 1), Is.Null);

            key.Press(Start + 2);
            Assert.That(key.Release(Start + 2.1), Is.EqualTo(MorseSymbol.Dot));
        }

        [Test]
        public void 長点が出た後に取り消しても次を打てる()
        {
            var key = new MorseKey(0.2);
            key.Press(Start);
            key.Tick(Start + 0.2);
            key.Cancel();

            key.Press(Start + 1);
            Assert.That(key.Release(Start + 1.1), Is.EqualTo(MorseSymbol.Dot));
        }

        [Test]
        public void 無視の間に押し始めた入力は後で離しても出ない()
        {
            var key = new MorseKey(0.2);
            key.IgnorePressesUntil(Start + 0.25);
            key.Press(Start + 0.25 - Margin);

            Assert.That(key.Tick(Start + 1), Is.Null);
            Assert.That(key.Release(Start + 1.1), Is.Null);
        }

        [Test]
        public void 無視が終わった瞬間から打てる()
        {
            var key = new MorseKey(0.2);
            key.IgnorePressesUntil(Start + 0.25);
            key.Press(Start + 0.1);
            key.Release(Start + 0.15);

            key.Press(Start + 0.25);
            Assert.That(key.Release(Start + 0.3), Is.EqualTo(MorseSymbol.Dot));
        }

        [TestCase(0)]
        [TestCase(-0.2)]
        [TestCase(double.NaN)]
        public void 境界が正の数でなければ作れない(double threshold)
        {
            Assert.That(() => new MorseKey(threshold), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
