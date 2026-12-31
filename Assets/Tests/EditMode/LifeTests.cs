using System;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class LifeTests
    {
        private const double Invincible = 1.5;
        private const double Margin = 0.001;

        [Test]
        public void 触れるたびに1減り0になると尽きる()
        {
            var life = new Life(2, 0);

            Assert.That(life.TakeHit(0), Is.True);
            Assert.That(life.Remaining, Is.EqualTo(1));
            Assert.That(life.IsGone, Is.False);

            Assert.That(life.TakeHit(1), Is.True);
            Assert.That(life.IsGone, Is.True);

            Assert.That(life.TakeHit(2), Is.False);
            Assert.That(life.Remaining, Is.Zero);
        }

        [Test]
        public void 被弾した後は決めた長さだけ無敵になる()
        {
            var life = new Life(3, Invincible);
            Assert.That(life.IsInvincible(10), Is.False);
            life.TakeHit(10);

            Assert.That(life.IsInvincible(10 + Invincible - Margin), Is.True);
            Assert.That(life.TakeHit(10 + Invincible - Margin), Is.False);
            Assert.That(life.Remaining, Is.EqualTo(2));

            // 無敵の間に触れても、無敵は延びない
            Assert.That(life.TakeHit(10 + Invincible), Is.True);
            Assert.That(life.Remaining, Is.EqualTo(1));
        }

        [Test]
        public void 体力は1ずつ戻り最大を超えず尽きた後には戻らない()
        {
            var life = new Life(2, 0);
            life.Heal();
            Assert.That(life.Remaining, Is.EqualTo(2));
            life.TakeHit(0);
            life.Heal();
            Assert.That(life.Remaining, Is.EqualTo(2));
            life.TakeHit(1);
            life.TakeHit(2);
            life.Heal();
            Assert.That(life.IsGone, Is.True);
        }

        [Test]
        public void 無敵の長さを変えるといまの無敵にも効く()
        {
            var life = new Life(3, Invincible);
            life.TakeHit(10);
            life.InvincibleTime = 2 * Invincible;

            Assert.That(life.IsInvincible(10 + (2 * Invincible) - Margin), Is.True);
            Assert.That(life.IsInvincible(10 + (2 * Invincible)), Is.False);
            Assert.That(() => life.InvincibleTime = -1, Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase(0, 1)]
        [TestCase(3, -1)]
        [TestCase(3, double.NaN)]
        public void 使えない設定は断る(int max, double invincibleTime)
        {
            Assert.That(() => new Life(max, invincibleTime), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
