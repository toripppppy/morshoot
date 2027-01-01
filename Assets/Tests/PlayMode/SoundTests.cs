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
        public IEnumerator ゲームを始めるボタンとほかのボタンで音が違い鍵のかかったボタンでは外れの音が鳴る()
        {
            yield return Load("Menu");
            Assert.That(_played, Is.Empty, "開いただけで鳴っている");
            yield return Choose("START", Sound.MenuClick);
            yield return Choose("TITLE", Sound.MenuBack);
            yield return Choose("START", Sound.MenuClick);
            yield return Choose("OVERLOAD", Sound.AttackMiss);
            yield return Choose("NORMAL", Sound.MenuClick);
            yield return Choose("STAGE 2", Sound.AttackMiss);
            yield return Choose("STAGE 1", Sound.MenuStart);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));

            yield return Load("Menu");
            yield return Choose("TUTORIAL", Sound.MenuStart);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
        }

        [UnityTest]
        public IEnumerator メニューで戻るとボタンでもEscでも戻る音が1回鳴る()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return Load("Menu");
            yield return Escape(false);
            yield return Choose("SETTINGS", Sound.MenuClick);
            yield return Escape(true);
            yield return Choose("SETTINGS", Sound.MenuClick);
            yield return Choose("CLOSE", Sound.MenuBack);
            yield return Choose("START", Sound.MenuClick);
            yield return Choose("NORMAL", Sound.MenuClick);
            yield return Escape(true);
            yield return Choose("NORMAL", Sound.MenuClick);
            yield return Choose("MODE SELECT", Sound.MenuBack);
            yield return Escape(true);
            yield return Escape(false);
        }

        [UnityTest]
        public IEnumerator ゲームをEscで離れると戻る音が1回だけ鳴る([Values("play", "tutorial", "result")] string scene)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            StageChoice.ChosenMode = GameMode.Learn;
            StageChoice.Index = scene == "tutorial" ? StageChoice.Tutorial : 0;
            yield return Load("Game");
            if (scene == "result")
            {
                Object.FindAnyObjectByType<EnemySpawner>().Begin(StageScript.Parse(""));
                yield return Frames(4);
                Assert.That(Object.FindAnyObjectByType<GameSession>().IsOver, Is.True);
            }

            yield return Escape(true);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Menu"));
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
        public IEnumerator 結果を出さずに次のステージへ進むときも始まりの音が1回だけ鳴る([Values(GameMode.Normal, GameMode.Operator)] GameMode mode)
        {
            StageChoice.ChosenMode = mode;
            yield return Load("Game");
            Object.FindAnyObjectByType<EnemySpawner>().Begin(StageScript.Parse(""));
            yield return Frames(4);
            Assert.That(_played, Is.Empty, "進む前に鳴った");
            for (var start = Time.time; StageChoice.Index == 0 && Time.time - start < 5;)
            {
                yield return null;
            }

            yield return Frames(4);
            Assert.That(StageChoice.Index, Is.EqualTo(1));
            Assert.That(_played, Is.EqualTo(new[] { Sound.MenuStart }));
        }

        // 末尾に長い無音が付いた曲でも、決めた間隔ちょうどで次の周を重ね、波形が続くことを確かめる
        [UnityTest]
        public IEnumerator 曲は決めた間隔で頭に戻りつなぎ目に隙間も段差もない()
        {
            yield return Load("Menu");
            var rate = AudioSettings.outputSampleRate;
            var loop = rate / 2;
            var step = 2 * Mathf.PI * 200 / rate;
            var clip = AudioClip.Create("Tone", loop + (rate / 20), 1, rate, false);
            clip.SetData(Enumerable.Range(0, clip.samples).Select(i => i < loop ? Mathf.Sin(step * i) : 0).ToArray(), 0);

            // 前のテストの効果音が残っていると、録音に混ざる
            foreach (var source in _player.GetComponents<AudioSource>())
            {
                source.Stop();
            }

            var recorder = Object.FindAnyObjectByType<AudioListener>().gameObject.AddComponent<SoundRecorder>();
            var music = _player.GetComponent<LoopingMusic>();
            music.Play(clip, loop);
            for (var start = Time.realtimeSinceStartupAsDouble; recorder.Take().Length < rate * 2 && Time.realtimeSinceStartupAsDouble - start < 10;)
            {
                yield return null;
            }

            // 前後の始まりと終わりを除き、3周分をまたぐところを見る
            var heard = recorder.Take().SkipWhile(sample => sample == 0).Take(rate * 7 / 4).ToArray();
            Assert.That(heard, Has.Length.EqualTo(rate * 7 / 4));
            var peak = heard.Take(loop / 2).Max();
            Assert.That(peak, Is.GreaterThan(0.1f));
            for (var i = 1; i < heard.Length; i++)
            {
                Assert.That(Mathf.Abs(heard[i] - heard[i - 1]), Is.LessThan(peak * step * 2.5f), $"{i} サンプル目に段差がある");
            }

            var window = rate / 200;
            for (var i = 0; i + window <= heard.Length; i += window)
            {
                Assert.That(heard.Skip(i).Take(window).Max(Mathf.Abs), Is.GreaterThan(peak * 0.9f), $"{i} サンプル目から音が途切れた");
            }

            music.Play(null, 0);
            Object.Destroy(clip);
        }

        [UnityTest]
        public IEnumerator 曲ごとに決めた間隔で次の周を予約する()
        {
            var clip = AudioClip.Create("Music", 44100 * 60, 1, 44100, false);
            var other = AudioClip.Create("Other", 44100 * 60, 1, 44100, false);
            SetMusic(clip, other);
            SetLoops(44100 * 20, 44100 * 30);

            // 開いた直後に、いまの周と次の周の2つを予約する
            var music = _player.GetComponent<LoopingMusic>();
            yield return Load("Menu");
            Assert.That(music.NextStart - AudioSettings.dspTime, Is.EqualTo(40).Within(2));
            yield return Load("Game");
            Assert.That(music.NextStart - AudioSettings.dspTime, Is.EqualTo(60).Within(2));

            SetMusic(null, null);
            SetLoops(0, 0);
            yield return Load("Menu");
            Object.Destroy(clip);
            Object.Destroy(other);
        }

        // ヘッドホンの抜き差しなどで出力先が変わると、Unity がすべての音を止める
        [UnityTest]
        public IEnumerator 音がすべて止められても曲は鳴り直す()
        {
            var stage = AudioClip.Create("Stage", 44100 * 60, 1, 44100, false);
            SetMusic(null, stage);
            yield return Load("Game");
            Assert.That(Music(), Is.Not.Empty);
            foreach (var source in Music())
            {
                source.Stop();
            }

            Assert.That(Music(), Is.Empty);
            yield return Frames(3);
            Assert.That(Music(), Is.Not.Empty);
            SetMusic(null, null);
            yield return Load("Menu");
            Object.Destroy(stage);
        }

        // MP3 は前後の端数をなくせない。端数を除いた長さで繰り返し、余分な無音は残さない
        [Test]
        public void ステージの曲は240拍ちょうどで繰り返し余分な無音が付いていない()
        {
            var player = new SerializedObject(Resources.Load<SoundPlayer>(SoundPlayer.PrefabName));
            var clip = (AudioClip)player.FindProperty("_stageMusic").objectReferenceValue;
            var loop = player.FindProperty("_stageLoopSamples").intValue;
            Assert.That(AssetDatabase.GetAssetPath(clip), Does.EndWith(".mp3"));
            Assert.That((double)loop / clip.frequency, Is.EqualTo(240 * 60 / 135.0).Within(0.00001));
            Assert.That((float)(clip.samples - loop) / clip.frequency, Is.InRange(0, 0.05f));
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
                Assert.That(_played, Is.EqualTo(enemy == enemies[0] ? new Sound[0] : new[] { Sound.WordCombo1 }), "途中の文字の音のほかが鳴っている");
                foreach (var symbol in enemy.Target.Code)
                {
                    enemy.Target.Strike(symbol);
                }

                enemy.Shatter();
            }

            var expected = line.Contains("wall") ? Sound.WallBreak : line.Contains("boss") ? Sound.BossBreak : enemies.Length > 1 ? Sound.WordBreak : Sound.LetterBreak;
            Assert.That(_played, Is.EqualTo(enemies.Length > 1 ? new[] { Sound.WordCombo1, expected } : new[] { expected }));
        }

        [UnityTest]
        public IEnumerator 単語の文字を倒すたびに高い音になり最後は撃破の音だけで次の単語では最初の音に戻る()
        {
            yield return Load("Game");
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _spawner.Begin(StageScript.Parse("0 [WAVE] straight 0.5\n1 MORSHOOT boss\nTEA next"));
            yield return Until(() => _spawner.Enemies.Count == 4);

            // 端から順でなくても、倒した数で決まる
            Break(_spawner.Enemies.Reverse());
            Assert.That(_played, Is.EqualTo(new[] { Sound.WordCombo1, Sound.WordCombo2, Sound.WordCombo3, Sound.WordBreak }));

            _played.Clear();
            yield return Until(() => _spawner.Enemies.Count == 8);
            Break(_spawner.Enemies);
            Assert.That(_played, Is.EqualTo(new[]
            {
                Sound.WordCombo1, Sound.WordCombo2, Sound.WordCombo3, Sound.WordCombo4,
                Sound.WordCombo5, Sound.WordCombo6, Sound.WordCombo7, Sound.WordBreak,
            }));

            _played.Clear();
            yield return Until(() => _spawner.Enemies.Count == 3);
            Break(_spawner.Enemies);
            Assert.That(_played, Is.EqualTo(new[] { Sound.WordCombo1, Sound.WordCombo2, Sound.BossBreak }));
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
            SetMusic(null, null);
            yield return Load("Menu");
            Assert.That(Music(), Is.Empty, "枠が空なのに鳴っている");

            var (menu, stage) = (AudioClip.Create("Menu", 44100 * 60, 1, 44100, false), AudioClip.Create("Stage", 44100 * 60, 1, 44100, false));
            SetMusic(menu, stage);
            yield return Load("Menu");
            Assert.That(Music().Select(source => source.clip).Distinct(), Is.EqualTo(new[] { menu }));
            yield return Load("Game");
            Assert.That(Music().Select(source => source.clip).Distinct(), Is.EqualTo(new[] { stage }));
            Assert.That(Music().Select(source => source.volume), Is.All.EqualTo(Resources.FindObjectsOfTypeAll<GameTuning>().Single().MusicVolume));

            // 2つの音源のうち、いま鳴らしているほう。もう片方は、次の周を待っている
            var music = Music()[0];

            music.time = 30;
            yield return Load("Game");
            Assert.That(music.time, Is.GreaterThanOrEqualTo(30), "再挑戦で曲が頭に戻った");
            Assert.That(music.isPlaying, Is.True);

            SetMusic(null, null);
            yield return Load("Menu");
            Assert.That(Music(), Is.Empty);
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
                [Sound.MenuBack] = "morshoot_menu_back",
            };
            for (var i = 0; i < 7; i++)
            {
                names[Sound.WordCombo1 + i] = $"morshoot_word_combos_{i + 1}";
            }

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

        private static IEnumerator Until(Func<bool> condition)
        {
            for (var start = Time.time; !condition();)
            {
                Assert.That(Time.time - start, Is.LessThan(5), "時間内に起きなかった");
                yield return null;
            }
        }

        private static void Break(IEnumerable<Enemy> parts)
        {
            foreach (var part in parts.ToArray())
            {
                foreach (var symbol in part.Target.Code)
                {
                    part.Target.Strike(symbol);
                }

                part.Shatter();
            }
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

        private IEnumerator Escape(bool goesBack)
        {
            _played.Clear();
            Press(_keyboard.escapeKey);
            yield return Frames(3);
            Release(_keyboard.escapeKey);
            yield return Frames(3);
            Assert.That(_played, Is.EqualTo(goesBack ? new[] { Sound.MenuBack } : new Sound[0]));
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

        private void SetLoops(int menu, int stage)
        {
            var player = new SerializedObject(_player);
            player.FindProperty("_menuLoopSamples").intValue = menu;
            player.FindProperty("_stageLoopSamples").intValue = stage;
            player.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>鳴っているか、次の周を待っている音楽の音源</summary>
        private AudioSource[] Music()
        {
            return _player.GetComponents<AudioSource>().Where(source => source.clip != null && source.isPlaying).ToArray();
        }

        private void SetMusic(AudioClip menu, AudioClip stage)
        {
            var player = new SerializedObject(_player);
            player.FindProperty("_menuMusic").objectReferenceValue = menu;
            player.FindProperty("_stageMusic").objectReferenceValue = stage;
            player.FindProperty("_stageLoopSamples").intValue = 0;
            player.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
