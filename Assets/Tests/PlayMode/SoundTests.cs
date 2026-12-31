using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Morshoot.Tests
{
    /// <summary>場面ごとに決めた効果音が鳴り、音楽の枠が働くことを確かめる。聞こえ方は遊んで確かめる。</summary>
    public class SoundTests : SteadyInputTestFixture
    {
        private readonly List<Sound> _played = new();
        private SoundPlayer _player;
        private Keyboard _keyboard;
        private EnemySpawner _spawner;
        private Transform _body;

        public override void Setup()
        {
            base.Setup();
            SeparateRecords.Clear();
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            _played.Clear();
            _player = Object.FindAnyObjectByType<SoundPlayer>();
            _player.Played += _played.Add;
        }

        public override void TearDown()
        {
            _player.Played -= _played.Add;
            SetMusic(null, null);
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            SeparateRecords.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator ゲームを始めるボタンとほかのボタンで音が違い鍵のかかったステージでは鳴らない()
        {
            yield return Load("Menu");
            Assert.That(_played, Is.Empty, "開いただけで鳴っている");
            yield return Choose("START", Sound.MenuClick);
            yield return Choose("TITLE", Sound.MenuClick);
            yield return Choose("START", Sound.MenuClick);
            yield return Choose("NORMAL", Sound.MenuClick);
            yield return Choose("STAGE 2", null);
            yield return Choose("STAGE 1", Sound.MenuStart);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));

            yield return Load("Menu");
            yield return Choose("TUTORIAL", Sound.MenuStart);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
        }

        [UnityTest]
        public IEnumerator 結果画面でもゲームを始めるボタンだけ始まりの音にする([Values("NEXT STAGE", "RETRY", "STAGE SELECT")] string label)
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return Load("Game");
            Object.FindAnyObjectByType<EnemySpawner>().Begin(StageScript.Parse(""));
            yield return Frames(4);
            yield return Choose(label, label == "STAGE SELECT" ? Sound.MenuClick : Sound.MenuStart);
        }

        [UnityTest]
        public IEnumerator 決定の音は場面が変わっても途切れない()
        {
            yield return Load("Menu");
            yield return Choose("TUTORIAL", Sound.MenuStart);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            Assert.That(Object.FindObjectsByType<SoundPlayer>().Single(), Is.SameAs(_player));
            Assert.That(_player.GetComponents<AudioSource>().Any(source => source.isPlaying), Is.True);
        }

        [UnityTest]
        public IEnumerator 文字と単語と壁とボスで決めた音が1回だけ鳴る(
            [Values("0 E straight 0.5", "0 [AN] straight 0.5", "0 ****X*** wall", "0 TI boss")] string line)
        {
            yield return Load("Game");
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            spawner.Begin(StageScript.Parse(line));
            yield return Frames(3);
            var enemies = spawner.Enemies.ToArray();
            Assert.That(enemies, Is.Not.Empty);
            foreach (var enemy in enemies)
            {
                Assert.That(_played, Is.Empty, "すべて倒す前に鳴っている");
                foreach (var symbol in enemy.Target.Code)
                {
                    enemy.Target.Strike(symbol);
                }

                enemy.Shatter();
            }

            var expected = line.Contains("wall") ? Sound.WallBreak : line.Contains("boss") ? Sound.BossBreak : enemies.Length > 1 ? Sound.WordBreak : Sound.LetterBreak;
            Assert.That(_played, Is.EqualTo(new[] { expected }));
        }

        [UnityTest]
        public IEnumerator 弾は撃った瞬間ではなく着いたときに正誤の音が鳴る([Values('S', 'E', 'T')] char letter)
        {
            yield return OpenField();
            _spawner.Spawn(letter, new Vector2(0, 3));
            yield return Tap();
            Assert.That(_played, Is.Empty, "撃った瞬間に鳴っている");

            yield return Frames(60);
            Assert.That(_played, Is.EquivalentTo(letter switch
            {
                'S' => new[] { Sound.AttackCorrect },
                'E' => new[] { Sound.AttackCorrect, Sound.LetterBreak },
                _ => new[] { Sound.AttackMiss },
            }));
        }

        [UnityTest]
        public IEnumerator 外した弾は壁のブロックに弾かれたときだけ鳴る([Values] bool walled)
        {
            yield return OpenField();
            if (walled)
            {
                _spawner.Begin(StageScript.Parse("speed 0.1\n0 ****X*** wall"));
                yield return Frames(60);
                var window = _spawner.Enemies.Single();
                _body.position = new Vector3(window.transform.position.x + (2 * Wall.HalfWindow), -4);
            }

            yield return Tap();
            Assert.That(_played, Is.Empty);
            yield return Frames(90);
            Assert.That(_played, Is.EqualTo(walled ? new[] { Sound.AttackMiss } : new Sound[0]));
        }

        [UnityTest]
        public IEnumerator 被弾すると1回だけ鳴り無敵の間は鳴らない([Values] bool byShot)
        {
            yield return OpenField();
            if (byShot)
            {
                Object.FindAnyObjectByType<EnemyShots>().Fire(_body.position + (Vector3.up * 0.5f));
            }
            else
            {
                _spawner.Spawn('E', _body.position);
            }

            yield return Frames(30);
            Assert.That(_played, Is.EqualTo(new[] { Sound.PlayerDamaged }));
            _spawner.Spawn('T', _body.position);
            yield return Frames(5);
            Assert.That(_played, Has.Count.EqualTo(1), "無敵の間に鳴っている");
        }

        [UnityTest]
        public IEnumerator 音楽は枠に入れた曲だけを場面ごとに繰り返し同じ曲は頭に戻さない()
        {
            var music = _player.GetComponents<AudioSource>().Single(source => source.loop);
            SetMusic(null, null);
            yield return Load("Menu");
            Assert.That(music.isPlaying, Is.False, "枠が空なのに鳴っている");

            var (menu, stage) = (AudioClip.Create("Menu", 44100 * 60, 1, 44100, false), AudioClip.Create("Stage", 44100 * 60, 1, 44100, false));
            SetMusic(menu, stage);
            yield return Load("Menu");
            Assert.That((music.clip, music.isPlaying), Is.EqualTo((menu, true)));
            yield return Load("Game");
            Assert.That((music.clip, music.isPlaying), Is.EqualTo((stage, true)));
            Assert.That(music.volume, Is.EqualTo(Resources.FindObjectsOfTypeAll<GameTuning>().Single().MusicVolume));

            music.time = 30;
            yield return Load("Game");
            Assert.That(music.time, Is.GreaterThanOrEqualTo(30), "再挑戦で曲が頭に戻った");
            Assert.That(music.isPlaying, Is.True);

            SetMusic(null, null);
            yield return Load("Menu");
            Assert.That(music.isPlaying, Is.False);
            Object.Destroy(menu);
            Object.Destroy(stage);
        }

        [Test]
        public void 効果音は仕様の表のとおりに決まっていて遅れずに鳴らせる()
        {
            var names = new Dictionary<Sound, string>
            {
                [Sound.LetterBreak] = "morshoot_chr_break",
                [Sound.WordBreak] = "morshoot_word_break",
                [Sound.BossBreak] = "morshoot_boss_break",
                [Sound.WallBreak] = "morshoot_wall_break",
                [Sound.AttackCorrect] = "morshoot_player_attack_correct",
                [Sound.AttackMiss] = "morshoot_player_attack_miss",
                [Sound.PlayerDamaged] = "morshoot_player_damaged",
                [Sound.MenuStart] = "morshoot_menu_start",
                [Sound.MenuClick] = "morshoot_menu_click",
            };
            var clipOf = typeof(SoundPlayer).GetMethod("ClipOf", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                var clip = (AudioClip)clipOf.Invoke(_player, new object[] { sound });
                Assert.That(clip != null, Is.True, $"{sound} の音がない");
                Assert.That(clip.name, Is.EqualTo(names[sound]), sound.ToString());
                Assert.That(clip.preloadAudioData, Is.True, $"{sound} が初めて鳴るときに読み込みを待つ");
                Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), sound.ToString());
            }
        }

        // 曲は長いため、すべてを展開せずに持つ
        [Test]
        public void ステージの曲が決まっていてメニューは無音にする()
        {
            var player = new SerializedObject(Resources.Load<SoundPlayer>(SoundPlayer.PrefabName));
            var stage = (AudioClip)player.FindProperty("_stageMusic").objectReferenceValue;
            Assert.That(stage != null, Is.True);
            Assert.That(stage.name, Is.EqualTo("morshoot_game"));
            Assert.That(stage.loadType, Is.EqualTo(AudioClipLoadType.CompressedInMemory));
            Assert.That(player.FindProperty("_menuMusic").objectReferenceValue == null, Is.True);
        }

        private static IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return Frames(3);
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        /// <summary>敵の出ない戦場を開き、自機を下の中央に置く。</summary>
        private IEnumerator OpenField()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Load("Game");
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _spawner.Begin(StageScript.Parse("speed 0.1\n600 E straight 0.5"));
            _body = Object.FindAnyObjectByType<PlayerBody>().transform;
            _body.position = new Vector3(0, -4);
            yield return Frames(2);
        }

        private IEnumerator Tap()
        {
            Press(_keyboard.spaceKey);
            yield return Frames(2);
            Release(_keyboard.spaceKey);
            yield return Frames(2);
        }

        private IEnumerator Choose(string label, Sound? expected)
        {
            _played.Clear();
            Object.FindObjectsByType<MenuButton>().Single(button => button.Label.Split('\n')[0] == label).GetComponent<Button>().onClick.Invoke();
            Assert.That(_played, Is.EqualTo(expected is { } sound ? new[] { sound } : new Sound[0]), label);
            yield return Frames(3);
        }

        private void SetMusic(AudioClip menu, AudioClip stage)
        {
            var player = new SerializedObject(_player);
            player.FindProperty("_menuMusic").objectReferenceValue = menu;
            player.FindProperty("_stageMusic").objectReferenceValue = stage;
            player.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
