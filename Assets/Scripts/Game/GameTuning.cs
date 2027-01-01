using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>遊びながら調整する数値。初期値の根拠は docs/core/ の [仮] の項目</summary>
    [CreateAssetMenu(menuName = "Morshoot/Game Tuning")]
    public sealed class GameTuning : ScriptableObject
    {
        [Header("プレイ領域")]
        [SerializeField] private Vector2 _fieldSize = new(9, 12);

        [Header("自機")]
        [SerializeField, Min(0.1f)] private float _playerSpeed = 6;
        [Tooltip("Shift を押している間の速さ")]
        [SerializeField, Min(0.1f)] private float _playerSlowSpeed = 2;
        [SerializeField, Min(0.05f)] private float _playerRadius = 0.35f;
        [Tooltip("当たり判定の半径。自機の中心の丸も、この大きさになる")]
        [SerializeField, Min(0.01f)] private float _hitRadius = 0.1f;
        [SerializeField, Range(1, 10)] private int _maxLife = 3;
        [Tooltip("被弾した後の無敵の長さ(秒)")]
        [SerializeField, Range(0, 5)] private float _invincibleTime = 1.5f;

        [Header("符号")]
        [Tooltip("短点と長点の境界(秒)")]
        [SerializeField, Range(0.05f, 1)] private float _dashThreshold = 0.15f;
        [Tooltip("誤入力の直後に入力を無視する長さ(秒)。0なら無視しない")]
        [SerializeField, Range(0, 1)] private float _errorLockout = 0;
        [Tooltip("弾がプレイ領域の下から上まで飛ぶ時間(秒)")]
        [SerializeField, Range(0.05f, 2)] private float _bulletFlightTime = 0.5f;
        [Tooltip("2キーで、長点のすぐ後に次を打ったとき、2つの弾の間に空ける長さ。長点の後ろを縮めて空ける")]
        [SerializeField, Min(0)] private float _bulletGap = 0.5f;
        [Tooltip("自機と敵のそばの符号を、打ち終えるか誤った後に残す時間(秒)")]
        [SerializeField, Range(0, 2)] private float _keyedCodeLinger = 0.4f;

        [Header("狙い方")]
        [Tooltip("弾が当たる、敵の中心からの左右の距離")]
        [SerializeField, Range(0.1f, 1)] private float _aimReach = 0.7f;

        [Header("信号音")]
        [Tooltip("音の高さ(Hz)")]
        [SerializeField, Range(200, 1200)] private int _toneFrequency = 600;
        [SerializeField, Range(0, 1)] private float _toneVolume = 0.25f;
        [Tooltip("ごく短い1打でも鳴らす長さ(秒)")]
        [SerializeField, Range(0, 0.1f)] private float _minToneTime = 0.04f;
        [Tooltip("2キーで「・」を鳴らす長さ(秒)")]
        [SerializeField, Range(0.02f, 0.2f)] private float _dotToneTime = 0.07f;
        [Tooltip("2キーで「−」をすぐ離しても鳴らす長さ(秒)")]
        [SerializeField, Range(0.05f, 0.5f)] private float _dashToneTime = 0.2f;
        [Tooltip("2キーで続けて打ったとき、音の間に入れる無音の長さ(秒)")]
        [SerializeField, Range(0, 0.05f)] private float _toneGap = 0.02f;

        [Header("効果音と音楽")]
        [Tooltip("効果音の大きさ。1なら、音のファイルのまま")]
        [SerializeField, Range(0, 1)] private float _effectVolume = 1;
        [Tooltip("音楽の大きさ。信号音の邪魔をしない大きさにする")]
        [SerializeField, Range(0, 1)] private float _musicVolume = 0.5f;

        [Header("敵")]
        [SerializeField, Min(0.1f)] private float _enemySpeed = 1.2f;
        [Tooltip("枠の上から、文字の全体が見える位置まで飛び込む時間(秒)")]
        [SerializeField, Range(0.01f, 1)] private float _entranceTime = 0.15f;
        [Tooltip("現れてから、その時間のうちに下りる距離。1なら、文字の全体がちょうど枠に入る")]
        [SerializeField, Range(0, 3)] private float _entranceDistance = 1;
        [Tooltip("蛇行する敵が、中心から左右に揺れる距離")]
        [SerializeField, Range(0, 3)] private float _weaveWidth = 1;
        [Tooltip("蛇行する敵が、1往復する時間(秒)")]
        [SerializeField, Min(0.5f)] private float _weavePeriod = 4;

        [Header("発砲の演出")]
        [Tooltip("火花の1コマの時間(秒)。2コマで消える。0なら出さない")]
        [SerializeField, Range(0, 0.5f)] private float _sparkFrameTime = 0.06f;

        [Header("撃破の演出")]
        [Tooltip("破片と符号が消えるまでの時間(秒)。0なら演出を出さない")]
        [SerializeField, Range(0, 2)] private float _shatterTime = 0.7f;
        [Tooltip("破片が散る距離")]
        [SerializeField, Range(0, 3)] private float _shatterDistance = 2;
        [Tooltip("単語の文字を倒したとき、縮むのにかかる時間(秒)")]
        [SerializeField, Range(0.01f, 1)] private float _shrinkTime = 0.15f;
        [Tooltip("壁のブロックが崩れ落ちて消えるまでの時間(秒)。0なら出さない")]
        [SerializeField, Range(0, 2)] private float _crumbleTime = 0.9f;
        [Tooltip("単語の文字が縮んだ後の大きさ。1なら縮まない")]
        [SerializeField, Range(0.1f, 1)] private float _fallenScale = 0.4f;
        [Tooltip("ボスを倒したときの、スローの速さ。1なら普段と同じ")]
        [SerializeField, Range(0.05f, 1)] private float _finaleSpeed = 0.25f;

        [Header("被弾の演出")]
        [Tooltip("画面が揺れる時間(秒)。0なら揺らさない")]
        [SerializeField, Range(0, 1)] private float _shakeTime = 0.3f;
        [Tooltip("画面が揺れる距離。0.3を超えると、揺れた瞬間にプレイ領域の端が画面から切れる")]
        [SerializeField, Range(0, 1)] private float _shakeDistance = 0.25f;

        [Header("射手と敵弾")]
        [Tooltip("射手が止まる、領域の上端からの距離")]
        [SerializeField, Range(0.5f, 6)] private float _shooterDepth = 2;
        [Tooltip("射手が止まっている時間(秒)")]
        [SerializeField, Min(0)] private float _shooterStay = 6;
        [Tooltip("射手が撃つ間隔(秒)。止まってから1発目までの時間でもある")]
        [SerializeField, Min(0.1f)] private float _shotInterval = 1.8f;
        [Tooltip("直進と蛇行の敵が撃つモードで、出てから1発目までの時間(秒)")]
        [SerializeField, Min(0)] private float _enemyFirstShot = 0.8f;
        [Tooltip("直進と蛇行の敵は、自機がこれより近いと撃たない")]
        [SerializeField, Min(0)] private float _enemyHoldDistance = 3.5f;
        [Tooltip("敵弾が1秒に進む距離")]
        [SerializeField, Min(0.1f)] private float _shotSpeed = 3;
        [SerializeField, Min(0.01f)] private float _shotRadius = 0.15f;

        [Header("ボス")]
        [Tooltip("ボスが止まる、領域の上端からの距離")]
        [SerializeField, Range(0.5f, 6)] private float _bossDepth = 2.5f;
        [Tooltip("中心から左右に揺れる距離")]
        [SerializeField, Range(0, 3)] private float _bossSwayWidth = 1.2f;
        [Tooltip("単語が長く、プレイ領域を広げるときに、左右に揺れる距離")]
        [SerializeField, Range(0, 3)] private float _bossWideSwayWidth = 0.7f;
        [Tooltip("1往復する時間(秒)")]
        [SerializeField, Min(0.5f)] private float _bossSwayPeriod = 8;
        [Tooltip("撃つ間隔(秒)")]
        [SerializeField, Min(0.1f)] private float _bossShotInterval = 2.4f;
        [Tooltip("残りの文字が少なくなった後に、撃つ間隔(秒)")]
        [SerializeField, Min(0.1f)] private float _bossAngryShotInterval = 1.4f;
        [Tooltip("撃つ間隔が短くなる、残りの文字数")]
        [SerializeField, Min(0)] private int _bossAngryParts = 2;
        [Tooltip("止まるか組み変わってから、最初の攻撃までの時間(秒)")]
        [SerializeField, Range(0, 5)] private float _bossRestTime = 1;
        [Tooltip("雷を落とす前に、線で知らせる時間(秒)")]
        [SerializeField, Range(0.1f, 3)] private float _bossWarningTime = 0.8f;
        [Tooltip("壁や文字を出す、ボスから下への距離")]
        [SerializeField, Range(1, 5)] private float _bossSummonDepth = 1.6f;
        [Tooltip("ボスが出した壁が開ききるまでの時間(秒)。壁も棘も、この間は触れてもダメージを受けない")]
        [SerializeField, Range(0.01f, 2)] private float _wallOpenTime = 0.35f;
        [Tooltip("輪に並んだ文字の、輪の半径")]
        [SerializeField, Range(0.5f, 3)] private float _bossCircleRadius = 1.9f;
        [Tooltip("輪が1周する時間(秒)")]
        [SerializeField, Min(1)] private float _bossCirclePeriod = 10;
        [Tooltip("倒した単語の文字が回り、次の単語に組み変わる時間(秒)")]
        [SerializeField, Range(0.1f, 5)] private float _bossChangeTime = 1.6f;
        [Tooltip("組み変わる文字が回る輪の半径")]
        [SerializeField, Range(0.5f, 3)] private float _bossChangeRadius = 1.6f;

        [Header("ボスの攻撃")]
        [Tooltip("扇の、隣の弾との角度")]
        [SerializeField, Range(1, 60)] private float _bossFanAngle = 14;
        [Tooltip("雨の隙間が、1回ごとに動く大きさ(ラジアン)")]
        [SerializeField, Range(0.1f, 3)] private float _bossRainStep = 0.9f;
        [Tooltip("雨を出す、ボスから下への距離。文字と符号に重ねない")]
        [SerializeField, Range(0, 5)] private float _bossRainDepth = 1;
        [Tooltip("蛇の、弾と弾の間の時間(秒)")]
        [SerializeField, Range(0.02f, 1)] private float _bossSnakeGap = 0.12f;
        [Tooltip("蛇の弾が、左右にうねる幅")]
        [SerializeField, Range(0, 3)] private float _bossSnakeWidth = 0.6f;
        [Tooltip("蛇の弾が、左右に1往復する時間(秒)")]
        [SerializeField, Min(0.1f)] private float _bossSnakePeriod = 1.2f;
        [Tooltip("渦の向きが、1回ごとに回る角度")]
        [SerializeField, Range(1, 90)] private float _bossSpiralAngle = 13;
        [Tooltip("渦の弾の、速さの倍率")]
        [SerializeField, Range(0.1f, 3)] private float _bossSpiralSpeed = 0.8f;
        [Tooltip("息を端から端まで振る時間(秒)")]
        [SerializeField, Range(0.1f, 5)] private float _bossBreathTime = 1.2f;
        [Tooltip("息を振る角度。真下から片側へ")]
        [SerializeField, Range(10, 90)] private float _bossBreathAngle = 60;
        [Tooltip("雷の列の間隔")]
        [SerializeField, Range(0.5f, 5)] private float _bossBoltSpacing = 2.2f;
        [Tooltip("雷の弾の、速さの倍率")]
        [SerializeField, Range(1, 6)] private float _bossBoltSpeed = 5;
        [Tooltip("雷の1列の弾の数")]
        [SerializeField, Range(1, 20)] private int _bossBoltShots = 6;
        [Tooltip("雷の、弾と弾の間の時間(秒)")]
        [SerializeField, Range(0.01f, 0.5f)] private float _bossBoltShotGap = 0.04f;
        [Tooltip("同じ段階の攻撃を、少しずつずらして始める時間(秒)")]
        [SerializeField, Range(0, 3)] private float _bossStagger = 0.6f;
        [Tooltip("棘が落ちる、ふつうの敵に対する速さの倍率")]
        [SerializeField, Range(0.5f, 5)] private float _bossSpikeSpeed = 2.2f;

        [Header("文字の学習")]
        [Tooltip("合わせて何回倒すと、その文字の符号の表示を消すか。途中で誤っても数え直さない")]
        [SerializeField, Min(1)] private int _defeatsToMaster = 3;

        [Header("ステージの始まり")]
        [Tooltip("ステージ名が現れてから、左右へ消えるまでの時間(秒)。0なら出さない")]
        [SerializeField, Range(0, 5)] private float _stageIntroTime = 1.5f;
        [Tooltip("結果画面を出さずに次のステージへ進むとき、演出がすべて終わってから待つ時間(秒)")]
        [SerializeField, Range(0, 3)] private float _nextStageDelay = 0.5f;
        [Tooltip("次のステージへ続けて進んだとき、結果画面の暗い幕が上がりきるまでの時間(秒)")]
        [SerializeField, Range(0, 2)] private float _curtainTime = 0.4f;

        [Header("チュートリアル")]
        [Tooltip("敵の速さに掛ける倍率。符号を読む時間を取れるよう、ゆっくりにする")]
        [SerializeField, Range(0.1f, 2)] private float _tutorialSpeed = 0.5f;

        [Header("バディ")]
        [Tooltip("敵を倒したとき、跳ねて喜ぶ時間(秒)")]
        [SerializeField, Range(0, 3)] private float _buddyJoyTime = 0.9f;
        [Tooltip("誤って打ったとき、驚く時間(秒)")]
        [SerializeField, Range(0, 3)] private float _buddyOopsTime = 0.5f;
        [Tooltip("新しい案内が出たとき、話しかける時間(秒)")]
        [SerializeField, Range(0, 5)] private float _buddyCallTime = 1.6f;

        [Header("得点")]
        [Tooltip("符号1打あたりの基本点")]
        [SerializeField, Min(0)] private int _pointsPerSymbol = 100;
        [Tooltip("倍率が1上がるまでに、誤入力なしで倒す数")]
        [SerializeField, Min(1)] private int _comboPerMultiplier = 10;
        [SerializeField, Min(1)] private int _maxMultiplier = 5;
        [Tooltip("単語をすべて倒したときに、全部の文字の基本点に掛けて加える数")]
        [SerializeField, Min(0)] private float _wordBonus = 2;
        [Tooltip("壁を壊したときに、得点に掛ける数")]
        [SerializeField, Min(1)] private float _wallBonus = 1.5f;
        [Tooltip("単語と壁のボーナスの文字が消えるまでの時間(秒)")]
        [SerializeField, Range(0.1f, 3)] private float _wordBonusTime = 1;
        [Tooltip("倒した敵のそばに落ちる得点が消えるまでの時間(秒)")]
        [SerializeField, Range(0.1f, 3)] private float _scoreDropTime = 0.9f;

        [Header("タイトルの演出")]
        [Tooltip("題名が現れ始めるまでの間(秒)")]
        [SerializeField, Range(0, 3)] private float _titlePause = 0.5f;
        [Tooltip("始まってから、題名の全部の文字を倒すまでの時間(秒)。撃つ速さは、これに合わせて決まる")]
        [SerializeField, Range(5, 30)] private float _titleDefeatTime = 10;
        [Tooltip("全部倒してから、また現れ始めるまでの時間(秒)")]
        [SerializeField, Range(1, 10)] private float _titleRestTime = 3;

        /// <summary>原点を中心とするプレイ領域。広げていれば、その分も含む。</summary>
        public Rect Field
        {
            get
            {
                var size = _fieldSize + new Vector2(Widening, 0);
                return new Rect(-size / 2, size);
            }
        }

        /// <summary>いま、プレイ領域をもとの幅より広げている長さ。アセットには保存せず、FieldWidening が動かす。</summary>
        public float Widening { get; set; }

        /// <summary>1秒に進む距離</summary>
        public float PlayerSpeed => _playerSpeed;

        public float PlayerSlowSpeed => _playerSlowSpeed;

        public float PlayerRadius => _playerRadius;

        public float HitRadius => _hitRadius;

        public int MaxLife => _maxLife;

        public float InvincibleTime => _invincibleTime;

        public float DashThreshold => _dashThreshold;

        public float ErrorLockout => _errorLockout;

        /// <summary>弾が1秒に進む距離</summary>
        public float BulletSpeed => _fieldSize.y / _bulletFlightTime;

        public float BulletGap => _bulletGap;

        public float KeyedCodeLinger => _keyedCodeLinger;

        public float AimReach => _aimReach;

        public int ToneFrequency => _toneFrequency;

        public float ToneVolume => _toneVolume;

        public float MinToneTime => _minToneTime;

        public float DotToneTime => _dotToneTime;

        public float DashToneTime => _dashToneTime;

        public float ToneGap => _toneGap;

        public float EffectVolume => _effectVolume;

        public float MusicVolume => _musicVolume;

        public float EnemySpeed => _enemySpeed;

        public float WeaveWidth => _weaveWidth;

        public float WeavePeriod => _weavePeriod;

        public float SparkFrameTime => _sparkFrameTime;

        public float ShatterTime => _shatterTime;

        public float ShatterDistance => _shatterDistance;

        public float FinaleSpeed => _finaleSpeed;

        public float ShakeTime => _shakeTime;

        public float ShakeDistance => _shakeDistance;

        /// <summary>射手が止まる高さ</summary>
        public float ShooterStop => Field.yMax - _shooterDepth;

        public float ShooterStay => _shooterStay;

        public float ShotInterval => _shotInterval;

        public float EnemyFirstShot => _enemyFirstShot;

        public float EnemyHoldDistance => _enemyHoldDistance;

        public float ShotSpeed => _shotSpeed;

        public float ShotRadius => _shotRadius;

        /// <summary>ボスが止まる高さ</summary>
        public float BossStop => Field.yMax - _bossDepth;

        public float BossSwayWidth => _bossSwayWidth;

        public float BossWideSwayWidth => _bossWideSwayWidth;

        public float BossSwayPeriod => _bossSwayPeriod;

        public float BossShotInterval => _bossShotInterval;

        public float BossAngryShotInterval => _bossAngryShotInterval;

        public int BossAngryParts => _bossAngryParts;

        public float BossRestTime => _bossRestTime;

        public float BossWarningTime => _bossWarningTime;

        public float BossSummonDepth => _bossSummonDepth;

        public float WallOpenTime => _wallOpenTime;

        public float BossCircleRadius => _bossCircleRadius;

        public float BossCirclePeriod => _bossCirclePeriod;

        public float BossChangeTime => _bossChangeTime;

        public float BossChangeRadius => _bossChangeRadius;

        public float BossFanAngle => _bossFanAngle;

        public float BossRainStep => _bossRainStep;

        public float BossRainDepth => _bossRainDepth;

        public float BossSnakeGap => _bossSnakeGap;

        public float BossSnakeWidth => _bossSnakeWidth;

        public float BossSnakePeriod => _bossSnakePeriod;

        public float BossSpiralAngle => _bossSpiralAngle;

        public float BossSpiralSpeed => _bossSpiralSpeed;

        public float BossBreathTime => _bossBreathTime;

        public float BossBreathAngle => _bossBreathAngle;

        public float BossBoltSpacing => _bossBoltSpacing;

        public float BossBoltSpeed => _bossBoltSpeed;

        public int BossBoltShots => _bossBoltShots;

        public float BossBoltShotGap => _bossBoltShotGap;

        public float BossStagger => _bossStagger;

        public float BossSpikeSpeed => _bossSpikeSpeed;

        public ScoreRules ScoreRules => new(_pointsPerSymbol, _comboPerMultiplier, _maxMultiplier, _wordBonus, _wallBonus);

        public float WordBonusTime => _wordBonusTime;

        public float ScoreDropTime => _scoreDropTime;

        public float StageIntroTime => _stageIntroTime;

        public float NextStageDelay => _nextStageDelay;

        public float CurtainTime => _curtainTime;

        public float CrumbleTime => _crumbleTime;

        public float ShrinkTime => _shrinkTime;

        public float FallenScale => _fallenScale;

        public float EntranceTime => _entranceTime;

        public float EntranceDistance => _entranceDistance;

        public int DefeatsToMaster => _defeatsToMaster;

        public float TutorialSpeed => _tutorialSpeed;

        public float BuddyJoyTime => _buddyJoyTime;

        public float BuddyOopsTime => _buddyOopsTime;

        public float BuddyCallTime => _buddyCallTime;

        public float TitlePause => _titlePause;

        public float TitleDefeatTime => _titleDefeatTime;

        public float TitleRestTime => _titleRestTime;

        /// <summary>1つずつの範囲だけでは分からない問題を返す。なければ null</summary>
        public string FindProblem()
        {
            // 敵は領域の左右の端から1ずつ内側に出る
            return _fieldSize.x < 3 || _fieldSize.y < 3 ? "プレイ領域は縦横とも3以上にする" : null;
        }
    }
}
