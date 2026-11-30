/* ==============================================================================
 *  PIXEL ENGINE PLATFORMER: "LUMEN'S ASCENT" (Custom Level & Editor Edition)
 *  Version: 1.4.0.0
 *  Developer: PixelByte™ Studios
 *  Architecture: 2D Retro Game Engine
 *  Campaign: 35 levels + Custom Level Editor
 * ============================================================================== */

/*
NOTES:
1. Fix bug when closing Custom Level editor
2. Expanded campaign to 35 stages (v1.4)
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Raylib_cs;
using RayColor = Raylib_cs.Color;
using RayRect = Raylib_cs.Rectangle;

namespace PixelByte.Pixel
{
    #region Engine Metadata & Global Time

    public static class EngineInfo
    {
        public const string Title = "LUMEN'S ASCENT";
        public const string Version = "1.4.0.0-35Levels";
        public const string Studio = "PixelByte™ Studios";
    }

    public static class Time
    {
        public static float DeltaTime { get; internal set; }
        public static float TotalTime { get; internal set; }
    }

    #endregion

    #region Sound Manager

    public static class SoundManager
    {
        // Placeholder sound library (swap paths later when real assets ship)
        private const string SoundBasePath = @"C:\Users\Spide\source\repos\PixelGETestGame\PixelGETestGame";

        private static Sound _levelUp;
        private static Sound _liveLost;
        private static Sound _gameOver;
        private static Sound _enemyDefeat;
        private static Sound _jump;
        private static Music _bossMusic;
        private static bool _musicPlaying;

        private static bool _audioReady;

        public static void Load()
        {
            if (!Raylib.IsAudioDeviceReady())
                Raylib.InitAudioDevice();

            _levelUp = TryLoad("LEVELUP.wav");
            _liveLost = TryLoad("LIVELOST.wav");
            _gameOver = TryLoad("GAMEOVER.wav");
            _enemyDefeat = TryLoad("ENEMYDEFEAT.wav");
        _jump = TryLoad("JUMP.wav");

            _audioReady = Raylib.IsAudioDeviceReady();
        }

        private static Sound TryLoad(string fileName)
        {
            string path = Path.Combine(SoundBasePath, fileName);
            if (!File.Exists(path))
            {
                Console.WriteLine($"[SoundManager] Missing sound file: {path}");
                return new Sound();
            }
            return Raylib.LoadSound(path);
        }

        private static void Play(Sound sound)
        {
            if (!_audioReady || !Raylib.IsSoundReady(sound)) return;
            Raylib.PlaySound(sound);
        }

        public static void PlayLevelUp() => Play(_levelUp);
        public static void PlayLiveLost() => Play(_liveLost);
        public static void PlayGameOver() => Play(_gameOver);
        public static void PlayEnemyDefeat() => Play(_enemyDefeat);
        public static void PlayJump() => Play(_jump);
        public static void PlayGem() => Play(_jump);

        public static void PlayBossMusic()
        {
            if (!_audioReady || _musicPlaying) return;
            if (!Raylib.IsMusicReady(_bossMusic))
                _bossMusic = TryLoadMusic("Boss Fight");
            if (!Raylib.IsMusicReady(_bossMusic)) return;
            Raylib.PlayMusicStream(_bossMusic);
            _musicPlaying = true;
        }

        public static void UpdateMusic()
        {
            if (_musicPlaying && Raylib.IsMusicReady(_bossMusic))
                Raylib.UpdateMusicStream(_bossMusic);
        }

        public static void StopMusic()
        {
            if (Raylib.IsMusicReady(_bossMusic))
                Raylib.StopMusicStream(_bossMusic);
            _musicPlaying = false;
        }

        private static Music TryLoadMusic(string matchName)
        {
            // Exact filename (unicode brackets included); fuzzy-matches if spacing differs
            string path = Path.Combine(SoundBasePath, "-【 Boss Fight 】- .wav");
            if (!File.Exists(path))
            {
                try
                {
                    var wavs = Directory.GetFiles(SoundBasePath, "*.wav");
                    string? match = Array.Find(wavs,
                        f => Path.GetFileNameWithoutExtension(f).IndexOf(matchName, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (match != null) path = match;
                }
                catch { }
            }

            if (!File.Exists(path))
            {
                Console.WriteLine($"[SoundManager] Missing music file matching: {matchName}");
                return new Music();
            }
            return Raylib.LoadMusicStream(path);
        }

        public static void Unload()
        {
            if (!_audioReady) return;
            Raylib.UnloadSound(_levelUp);
            Raylib.UnloadSound(_liveLost);
            Raylib.UnloadSound(_gameOver);
            Raylib.UnloadSound(_enemyDefeat);
            Raylib.UnloadSound(_jump);
            if (Raylib.IsMusicReady(_bossMusic)) Raylib.UnloadMusicStream(_bossMusic);
            Raylib.CloseAudioDevice();
        }
    }

    #endregion

    #region Virtual Canvas & Display

    public class VirtualCanvas
    {
        public int VirtualWidth { get; }
        public int VirtualHeight { get; }
        public RenderTexture2D Target { get; private set; }

        public VirtualCanvas(int width, int height)
        {
            VirtualWidth = width;
            VirtualHeight = height;
            Target = Raylib.LoadRenderTexture(width, height);
            Raylib.SetTextureFilter(Target.Texture, TextureFilter.Point);
        }

        public void Begin()
        {
            Raylib.BeginTextureMode(Target);
            Raylib.ClearBackground(new RayColor(14, 16, 26, 255));
        }

        public void End()
        {
            Raylib.EndTextureMode();
        }

        public void DrawToWindow(int windowWidth, int windowHeight)
        {
            float scale = MathF.Min((float)windowWidth / VirtualWidth, (float)windowHeight / VirtualHeight);

            RayRect sourceRect = new RayRect(0.0f, 0.0f, VirtualWidth, -VirtualHeight);
            RayRect destRect = new RayRect(
                (windowWidth - (VirtualWidth * scale)) * 0.5f,
                (windowHeight - (VirtualHeight * scale)) * 0.5f,
                VirtualWidth * scale,
                VirtualHeight * scale
            );

            Raylib.DrawTexturePro(Target.Texture, sourceRect, destRect, Vector2.Zero, 0.0f, RayColor.White);
        }

        public Vector2 WindowToVirtual(Vector2 mouseWindowPos, int windowWidth, int windowHeight)
        {
            float scale = MathF.Min((float)windowWidth / VirtualWidth, (float)windowHeight / VirtualHeight);
            float offsetX = (windowWidth - (VirtualWidth * scale)) * 0.5f;
            float offsetY = (windowHeight - (VirtualHeight * scale)) * 0.5f;

            float vx = (mouseWindowPos.X - offsetX) / scale;
            float vy = (mouseWindowPos.Y - offsetY) / scale;

            return new Vector2(vx, vy);
        }

        public void Unload()
        {
            Raylib.UnloadRenderTexture(Target);
        }
    }

    #endregion

    #region Camera 2D & FX

    public class PixelCamera
    {
        public Vector2 Position;
        public Entity? Target;
        public float Smoothing = 0.12f;
        public float ShakeIntensity = 0.0f;
        public float ShakeDecay = 0.88f;

        private readonly int _viewportWidth;
        private readonly int _viewportHeight;
        private static readonly Random _rng = new Random();

        public PixelCamera(int viewportWidth, int viewportHeight)
        {
            _viewportWidth = viewportWidth;
            _viewportHeight = viewportHeight;
        }

        public void Shake(float intensity)
        {
            ShakeIntensity = MathF.Max(ShakeIntensity, intensity);
        }

        public void Update()
        {
            if (Target != null)
            {
                float targetX = Target.Position.X - (_viewportWidth * 0.5f);
                float targetY = Target.Position.Y - (_viewportHeight * 0.5f);

                Position.X += (targetX - Position.X) * Smoothing;
                Position.Y += (targetY - Position.Y) * Smoothing;
            }

            if (ShakeIntensity > 0.1f)
            {
                Position.X += ((float)_rng.NextDouble() * 2 - 1) * ShakeIntensity;
                Position.Y += ((float)_rng.NextDouble() * 2 - 1) * ShakeIntensity;
                ShakeIntensity *= ShakeDecay;
            }
            else
            {
                ShakeIntensity = 0.0f;
            }
        }

        public Vector2 ToScreen(Vector2 worldPos)
        {
            return new Vector2(MathF.Floor(worldPos.X - Position.X), MathF.Floor(worldPos.Y - Position.Y));
        }

        public Vector2 ToWorld(Vector2 screenPos)
        {
            return new Vector2(screenPos.X + Position.X, screenPos.Y + Position.Y);
        }
    }

    #endregion

    #region Particle Engine

    public struct Particle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public RayColor Color;
        public float Life;
        public float MaxLife;
        public float Size;
        public bool HasGravity;
    }

    public class ParticleSystem
    {
        private readonly List<Particle> _particles = new List<Particle>();
        private static readonly Random _rng = new Random();

        public void Emit(Vector2 position, int count, RayColor color, float speed = 40f, float life = 0.5f, float size = 2f, bool hasGravity = false)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (float)_rng.NextDouble() * MathF.PI * 2;
                float spd = (float)_rng.NextDouble() * speed;

                _particles.Add(new Particle
                {
                    Position = position,
                    Velocity = new Vector2(MathF.Cos(angle) * spd, MathF.Sin(angle) * spd),
                    Color = color,
                    Life = life,
                    MaxLife = life,
                    Size = size,
                    HasGravity = hasGravity
                });
            }
        }

        public void Update(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                if (p.HasGravity) p.Velocity.Y += 260f * dt;
                p.Position += p.Velocity * dt;
                p.Life -= dt;

                if (p.Life <= 0)
                    _particles.RemoveAt(i);
                else
                    _particles[i] = p;
            }
        }

        public void Draw(PixelCamera camera)
        {
            foreach (var p in _particles)
            {
                Vector2 screenPos = camera.ToScreen(p.Position);
                float alphaRatio = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
                byte alpha = (byte)(255 * alphaRatio);

                Raylib.DrawRectangle(
                    (int)screenPos.X,
                    (int)screenPos.Y,
                    (int)p.Size,
                    (int)p.Size,
                    new RayColor(p.Color.R, p.Color.G, p.Color.B, alpha)
                );
            }
        }
    }

    #endregion

    #region ECS & Collision Core

    public class BoxCollider
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsTrigger { get; set; }

        public BoxCollider(int width, int height, bool isTrigger = false)
        {
            Width = width;
            Height = height;
            IsTrigger = isTrigger;
        }

        public RayRect GetBounds(Vector2 pos) => new RayRect(pos.X, pos.Y, Width, Height);
    }

    public abstract class Entity
    {
        public string Name { get; set; }
        public Vector2 Position;
        public Vector2 Velocity;
        public BoxCollider? Collider { get; set; }
        public bool IsActive { get; set; } = true;
        public bool MarkedForRemoval { get; set; } = false;

        protected Entity(string name, Vector2 position)
        {
            Name = name;
            Position = position;
        }

        public virtual void Update(float dt, Scene scene) { }
        public virtual void Draw(PixelCamera camera) { }
    }

    #endregion

    #region Game Entities

    public class SolidBlock : Entity
    {
        public RayColor Color { get; set; }
        public RayColor TopHighlight { get; set; }

        public SolidBlock(Vector2 position, int width, int height, RayColor color)
            : base("SolidBlock", position)
        {
            Collider = new BoxCollider(width, height);
            Color = color;
            TopHighlight = new RayColor((byte)Math.Min(color.R + 35, 255), (byte)Math.Min(color.G + 35, 255), (byte)Math.Min(color.B + 35, 255), (byte)255);
        }

        public override void Draw(PixelCamera camera)
        {
            Vector2 screenPos = camera.ToScreen(Position);
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y, Collider!.Width, Collider.Height, Color);
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y, Collider.Width, 2, TopHighlight);
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y + Collider.Height - 1, Collider.Width, 1, new RayColor(0, 0, 0, 90));
        }
    }

    public class MovingPlatform : Entity
    {
        private readonly Vector2 _startPos;
        private readonly Vector2 _endPos;
        private readonly float _speed;
        private float _progress;
        private int _direction = 1;

        public MovingPlatform(Vector2 startPos, Vector2 endPos, int width, int height, float speed = 40f)
            : base("MovingPlatform", startPos)
        {
            _startPos = startPos;
            _endPos = endPos;
            _speed = speed;
            Collider = new BoxCollider(width, height);
        }

        public override void Update(float dt, Scene scene)
        {
            float totalDist = Vector2.Distance(_startPos, _endPos);
            if (totalDist > 0)
            {
                _progress += (_speed * dt / totalDist) * _direction;
                if (_progress >= 1.0f)
                {
                    _progress = 1.0f;
                    _direction = -1;
                }
                else if (_progress <= 0.0f)
                {
                    _progress = 0.0f;
                    _direction = 1;
                }

                Vector2 oldPos = Position;
                Position = Vector2.Lerp(_startPos, _endPos, _progress);
                Velocity = (Position - oldPos) / dt;
            }
        }

        public override void Draw(PixelCamera camera)
        {
            Vector2 screenPos = camera.ToScreen(Position);
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y, Collider!.Width, Collider.Height, new RayColor(95, 130, 160, 255));
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y, Collider.Width, 2, new RayColor(170, 210, 240, 255));
            for (int i = 5; i < Collider.Width - 4; i += 8)
            {
                Raylib.DrawRectangle((int)screenPos.X + i, (int)screenPos.Y + 3, 2, Collider.Height - 6, new RayColor(50, 70, 90, 255));
            }
        }
    }

    public class SpringPad : Entity
    {
        private float _bounceAnim = 0f;
        public float SpringForce = -350f;

        public SpringPad(Vector2 position) : base("SpringPad", position)
        {
            Collider = new BoxCollider(16, 6, isTrigger: true);
        }

        public void Bounce()
        {
            _bounceAnim = 0.2f;
        }

        public override void Update(float dt, Scene scene)
        {
            if (_bounceAnim > 0f) _bounceAnim -= dt;
        }

        public override void Draw(PixelCamera camera)
        {
            Vector2 screenPos = camera.ToScreen(Position);
            int offset = _bounceAnim > 0 ? -2 : 0;
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y + 3, 16, 3, new RayColor(180, 80, 60, 255));
            Raylib.DrawRectangle((int)screenPos.X + 2, (int)screenPos.Y + offset, 12, 3, new RayColor(255, 195, 45, 255));
        }
    }

    public class Gem : Entity
    {
        private readonly float _bobOffset;

        public Gem(Vector2 position) : base("Gem", position)
        {
            Collider = new BoxCollider(8, 8, isTrigger: true);
            _bobOffset = (float)new Random().NextDouble() * 10f;
        }

        public override void Draw(PixelCamera camera)
        {
            float bob = MathF.Sin(Time.TotalTime * 4.5f + _bobOffset) * 2f;
            Vector2 screenPos = camera.ToScreen(Position + new Vector2(0, bob));

            Raylib.DrawRectangle((int)screenPos.X + 2, (int)screenPos.Y, 4, 8, new RayColor(255, 220, 50, 255));
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y + 2, 8, 4, new RayColor(255, 240, 100, 255));
            Raylib.DrawRectangle((int)screenPos.X + 2, (int)screenPos.Y + 2, 4, 4, RayColor.White);
        }
    }

    public class SpikeHazard : Entity
    {
        public SpikeHazard(Vector2 position, int width) : base("SpikeHazard", position)
        {
            Collider = new BoxCollider(width, 8, isTrigger: true);
        }

        public override void Draw(PixelCamera camera)
        {
            Vector2 screenPos = camera.ToScreen(Position);
            int count = Math.Max(1, Collider!.Width / 8);
            for (int i = 0; i < count; i++)
            {
                int x = (int)screenPos.X + (i * 8);
                int y = (int)screenPos.Y + Collider.Height;

                Vector2 v1 = new Vector2(x, y);
                Vector2 v2 = new Vector2(x + 4, y - 8);
                Vector2 v3 = new Vector2(x + 8, y);

                Raylib.DrawTriangle(v1, v3, v2, new RayColor(235, 65, 65, 255));
                Raylib.DrawTriangleLines(v1, v3, v2, new RayColor(140, 20, 20, 255));
            }
        }
    }

    public class GoalFlag : Entity
    {
        public GoalFlag(Vector2 position) : base("GoalFlag", position)
        {
            Collider = new BoxCollider(16, 30, isTrigger: true);
        }

        public override void Draw(PixelCamera camera)
        {
            Vector2 screenPos = camera.ToScreen(Position);
            Raylib.DrawRectangle((int)screenPos.X + 1, (int)screenPos.Y, 2, 30, new RayColor(190, 200, 210, 255));
            float wave = MathF.Sin(Time.TotalTime * 6f) * 2f;
            Raylib.DrawRectangle((int)screenPos.X + 3, (int)screenPos.Y + 2, (int)(11 + wave), 9, new RayColor(50, 225, 130, 255));
            Raylib.DrawRectangle((int)screenPos.X + 3, (int)screenPos.Y + 4, (int)(9 + wave), 5, new RayColor(130, 255, 180, 255));
        }
    }

    public class SlimeEnemy : Entity
    {
        private float _patrolDir;
        private const float Speed = 35f;

        public SlimeEnemy(Vector2 position, float initialDir = 1f) : base("SlimeEnemy", position)
        {
            Collider = new BoxCollider(12, 10);
            _patrolDir = initialDir;
            Velocity.X = Speed * _patrolDir;
        }

        public override void Update(float dt, Scene scene)
        {
            Velocity.Y += 520f * dt;
            Velocity.X = _patrolDir * Speed;

            Position.X += Velocity.X * dt;
            ResolveHorizontal(scene);

            Position.Y += Velocity.Y * dt;
            ResolveVertical(scene);
        }

        private void ResolveHorizontal(Scene scene)
        {
            RayRect selfRect = Collider!.GetBounds(Position);
            foreach (var entity in scene.Entities)
            {
                if (entity == this || entity.Collider == null || entity.Collider.IsTrigger || entity is Player) continue;

                if (Raylib.CheckCollisionRecs(selfRect, entity.Collider.GetBounds(entity.Position)))
                {
                    _patrolDir *= -1f;
                    break;
                }
            }
        }

        private void ResolveVertical(Scene scene)
        {
            RayRect selfRect = Collider!.GetBounds(Position);
            foreach (var entity in scene.Entities)
            {
                if (entity == this || entity.Collider == null || entity.Collider.IsTrigger || entity is Player) continue;

                var b = entity.Collider.GetBounds(entity.Position);
                if (Raylib.CheckCollisionRecs(selfRect, b))
                {
                    if (Velocity.Y > 0)
                    {
                        Position.Y = b.Y - Collider.Height;
                        Velocity.Y = 0;
                    }
                }
            }
        }

        public override void Draw(PixelCamera camera)
        {
            Vector2 screenPos = camera.ToScreen(Position);
            float squish = MathF.Sin(Time.TotalTime * 8f) * 1.5f;

            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y + (int)squish, 12, 10 - (int)squish, new RayColor(235, 75, 125, 255));
            Raylib.DrawRectangle((int)screenPos.X + 2, (int)screenPos.Y + 2 + (int)squish, 8, 4, new RayColor(255, 145, 185, 255));

            int lookOffset = _patrolDir > 0 ? 3 : 0;
            Raylib.DrawRectangle((int)screenPos.X + 2 + lookOffset, (int)screenPos.Y + 3 + (int)squish, 2, 2, RayColor.White);
            Raylib.DrawRectangle((int)screenPos.X + 6 + lookOffset, (int)screenPos.Y + 3 + (int)squish, 2, 2, RayColor.White);
            Raylib.DrawRectangle((int)screenPos.X + 3 + lookOffset, (int)screenPos.Y + 4 + (int)squish, 1, 1, RayColor.Black);
            Raylib.DrawRectangle((int)screenPos.X + 7 + lookOffset, (int)screenPos.Y + 4 + (int)squish, 1, 1, RayColor.Black);
        }
    }

    #endregion

    #region Player Character

    public class Player : Entity
    {
        private const float MoveSpeed = 120f;
        private const float Acceleration = 820f;
        private const float Friction = 700f;
        private const float JumpForce = -230f;
        private const float Gravity = 620f;

        private bool _isGrounded;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private int _facingDir = 1;

        public int Score = 0;
        public int Lives = 3;
        public bool LevelCompleted = false;
        private Vector2 _spawnPoint;

        public Player(Vector2 position) : base("Player", position)
        {
            Collider = new BoxCollider(10, 15);
            _spawnPoint = position;
        }

        public override void Update(float dt, Scene scene)
        {
            if (LevelCompleted || Lives <= 0) return;

            HandleInput(dt, scene);
            Velocity.Y += Gravity * dt;

            // X Movement
            Position.X += Velocity.X * dt;
            ResolveCollisions(scene, horizontal: true);

            // Y Movement
            Position.Y += Velocity.Y * dt;
            _isGrounded = false;
            ResolveCollisions(scene, horizontal: false);

            CheckTriggers(scene);

            // Pit Fall
            if (Position.Y > 450)
            {
                Die(scene);
            }
        }

        private void HandleInput(float dt, Scene scene)
        {
            float targetVelX = 0f;
            if (Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A))
            {
                targetVelX -= MoveSpeed;
                _facingDir = -1;
            }
            if (Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D))
            {
                targetVelX += MoveSpeed;
                _facingDir = 1;
            }

            if (targetVelX != 0)
                Velocity.X = MathF.Min(MathF.Max(Velocity.X + MathF.Sign(targetVelX) * Acceleration * dt, -MoveSpeed), MoveSpeed);
            else
            {
                if (Velocity.X > 0) Velocity.X = MathF.Max(0, Velocity.X - Friction * dt);
                else if (Velocity.X < 0) Velocity.X = MathF.Min(0, Velocity.X + Friction * dt);
            }

            if (_isGrounded) _coyoteTimer = 0.12f;
            else _coyoteTimer -= dt;

            if (Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.W) || Raylib.IsKeyPressed(KeyboardKey.Up))
                _jumpBufferTimer = 0.12f;
            else
                _jumpBufferTimer -= dt;

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                Velocity.Y = JumpForce;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                SoundManager.PlayJump();
                scene.Particles.Emit(Position + new Vector2(5, 15), 6, new RayColor(200, 200, 200, 255), 25f, 0.25f);
            }

            if ((Raylib.IsKeyReleased(KeyboardKey.Space) || Raylib.IsKeyReleased(KeyboardKey.W) || Raylib.IsKeyReleased(KeyboardKey.Up)) && Velocity.Y < -60f)
            {
                Velocity.Y = -60f;
            }
        }

        private void CheckTriggers(Scene scene)
        {
            RayRect playerRect = Collider!.GetBounds(Position);

            for (int i = scene.Entities.Count - 1; i >= 0; i--)
            {
                var entity = scene.Entities[i];
                if (entity == this || !entity.IsActive || entity.Collider == null) continue;

                RayRect otherRect = entity.Collider.GetBounds(entity.Position);
                if (Raylib.CheckCollisionRecs(playerRect, otherRect))
                {
                    if (entity is Gem gem)
                    {
                        Score += 100;
                        SoundManager.PlayGem();
                        scene.Particles.Emit(gem.Position + new Vector2(4, 4), 12, new RayColor(255, 230, 80, 255), speed: 50f, life: 0.4f);
                        entity.MarkedForRemoval = true;
                    }
                    else if (entity is SpikeHazard)
                    {
                        Die(scene);
                    }
                    else if (entity is SpringPad pad)
                    {
                        Velocity.Y = pad.SpringForce;
                        pad.Bounce();
                        scene.Particles.Emit(Position + new Vector2(5, 14), 10, new RayColor(255, 200, 60, 255), speed: 45f, life: 0.35f);
                    }
                    else if (entity is GoalFlag)
                    {
                        LevelCompleted = true;
                        SoundManager.PlayLevelUp();
                        scene.Particles.Emit(entity.Position + new Vector2(8, 8), 35, new RayColor(100, 255, 150, 255), speed: 75f, life: 0.8f);
                    }
                    else if (entity is SlimeEnemy enemy)
                    {
                        if (Velocity.Y > 0 && Position.Y + Collider.Height - Velocity.Y * Time.DeltaTime <= enemy.Position.Y + 4)
                        {
                            enemy.MarkedForRemoval = true;
                            Velocity.Y = JumpForce * 0.75f;
                            Score += 200;
                            SoundManager.PlayEnemyDefeat();
                            scene.Particles.Emit(enemy.Position + new Vector2(6, 4), 16, new RayColor(240, 80, 130, 255), speed: 60f, life: 0.5f, hasGravity: true);
                            scene.Camera.Shake(3.0f);
                        }
                        else
                        {
                            Die(scene);
                        }
                    }
                }
            }
        }

        private void ResolveCollisions(Scene scene, bool horizontal)
        {
            RayRect playerRect = Collider!.GetBounds(Position);

            foreach (var entity in scene.Entities)
            {
                if (entity == this || entity.Collider == null || entity.Collider.IsTrigger || entity is SlimeEnemy)
                    continue;

                RayRect otherRect = entity.Collider.GetBounds(entity.Position);

                if (Raylib.CheckCollisionRecs(playerRect, otherRect))
                {
                    if (horizontal)
                    {
                        if (Velocity.X > 0) Position.X = otherRect.X - Collider.Width;
                        else if (Velocity.X < 0) Position.X = otherRect.X + otherRect.Width;
                        Velocity.X = 0;
                    }
                    else
                    {
                        if (Velocity.Y > 0)
                        {
                            Position.Y = otherRect.Y - Collider.Height;
                            Velocity.Y = 0;
                            _isGrounded = true;

                            if (entity is MovingPlatform mp)
                            {
                                Position.X += mp.Velocity.X * Time.DeltaTime;
                            }
                        }
                        else if (Velocity.Y < 0)
                        {
                            Position.Y = otherRect.Y + otherRect.Height;
                            Velocity.Y = 0;
                        }
                    }
                    playerRect = Collider.GetBounds(Position);
                }
            }
        }

        public void Die(Scene scene)
        {
            scene.Particles.Emit(Position + new Vector2(5, 7), 24, new RayColor(70, 200, 255, 255), speed: 85f, life: 0.7f, hasGravity: true);
            scene.Camera.Shake(6.0f);
            Lives--;
            SoundManager.PlayLiveLost();
            if (Lives <= 0) SoundManager.PlayGameOver();
            Position = _spawnPoint;
            Velocity = Vector2.Zero;
        }

        public override void Draw(PixelCamera camera)
        {
            if (Lives <= 0) return;

            Vector2 screenPos = camera.ToScreen(Position);

            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y, Collider!.Width, Collider.Height, new RayColor(45, 175, 245, 255));
            Raylib.DrawRectangle((int)screenPos.X, (int)screenPos.Y, Collider.Width, 3, new RayColor(255, 95, 75, 255));

            int eyeOffset = _facingDir > 0 ? 3 : 1;
            Raylib.DrawRectangle((int)screenPos.X + eyeOffset, (int)screenPos.Y + 4, 3, 3, RayColor.White);
            Raylib.DrawRectangle((int)screenPos.X + eyeOffset + 4, (int)screenPos.Y + 4, 3, 3, RayColor.White);
            Raylib.DrawRectangle((int)screenPos.X + eyeOffset + (_facingDir > 0 ? 1 : 0), (int)screenPos.Y + 5, 2, 2, RayColor.Black);
            Raylib.DrawRectangle((int)screenPos.X + eyeOffset + 4 + (_facingDir > 0 ? 1 : 0), (int)screenPos.Y + 5, 2, 2, RayColor.Black);

            Raylib.DrawRectangle((int)screenPos.X + 1, (int)screenPos.Y + Collider.Height - 3, 3, 3, new RayColor(20, 20, 25, 255));
            Raylib.DrawRectangle((int)screenPos.X + Collider.Width - 4, (int)screenPos.Y + Collider.Height - 3, 3, 3, new RayColor(20, 20, 25, 255));
        }
    }

    #endregion

    #region Custom Level System & Serialization

    public enum ElementType
    {
        SolidBlock,
        Platform,
        Spike,
        Spring,
        Gem,
        Slime,
        Flag,
        PlayerSpawn
    }

    public class LevelElementData
    {
        public ElementType Type { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public int Width { get; set; } = 16;
        public int Height { get; set; } = 16;
        public float EndX { get; set; }
        public float EndY { get; set; }
        public float Speed { get; set; } = 40f;
    }

    public class CustomLevelData
    {
        public string Title { get; set; } = "Untitled Level";
        public string Author { get; set; } = "Anonymous";
        public float SpawnX { get; set; } = 20f;
        public float SpawnY { get; set; } = 120f;
        public List<LevelElementData> Elements { get; set; } = new List<LevelElementData>();

        public void SaveToFile(string path)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(path, json);
        }

        public static CustomLevelData LoadFromFile(string path)
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<CustomLevelData>(json) ?? new CustomLevelData();
        }
    }

    public static class CustomLevelManager
    {
        public const string LevelsDirectory = "Levels";

        public static void EnsureDirectoryAndSamples()
        {
            if (!Directory.Exists(LevelsDirectory))
            {
                Directory.CreateDirectory(LevelsDirectory);
            }

            string samplePath = Path.Combine(LevelsDirectory, "sample_cavern.json");
            if (!File.Exists(samplePath))
            {
                var sample = new CustomLevelData
                {
                    Title = "The Crystal Cavern",
                    Author = "PixelByte",
                    SpawnX = 20,
                    SpawnY = 130,
                    Elements = new List<LevelElementData>
                    {
                        new LevelElementData { Type = ElementType.SolidBlock, X = -20, Y = 160, Width = 380, Height = 30 },
                        new LevelElementData { Type = ElementType.Platform, X = 60, Y = 125, Width = 40, Height = 8 },
                        new LevelElementData { Type = ElementType.Platform, X = 130, Y = 95, Width = 45, Height = 8 },
                        new LevelElementData { Type = ElementType.Platform, X = 200, Y = 65, Width = 50, Height = 8 },
                        new LevelElementData { Type = ElementType.Spring, X = 145, Y = 89 },
                        new LevelElementData { Type = ElementType.Spike, X = 90, Y = 152, Width = 64, Height = 8 },
                        new LevelElementData { Type = ElementType.Gem, X = 75, Y = 105 },
                        new LevelElementData { Type = ElementType.Gem, X = 215, Y = 45 },
                        new LevelElementData { Type = ElementType.Slime, X = 135, Y = 80 },
                        new LevelElementData { Type = ElementType.Flag, X = 230, Y = 35 }
                    }
                };
                sample.SaveToFile(samplePath);
            }
        }

        public static List<string> GetLevelFiles()
        {
            EnsureDirectoryAndSamples();
            return new List<string>(Directory.GetFiles(LevelsDirectory, "*.json"));
        }

        public static (Scene Scene, Player Player) BuildFromCustomData(CustomLevelData data, int width, int height, int score = 0, int lives = 3)
        {
            var scene = new Scene(data.Title, width, height);
            var player = new Player(new Vector2(data.SpawnX, data.SpawnY));
            player.Score = score;
            player.Lives = lives;

            RayColor blockCol = new RayColor(50, 60, 80, 255);
            RayColor platformCol = new RayColor(65, 80, 105, 255);

            foreach (var elem in data.Elements)
            {
                switch (elem.Type)
                {
                    case ElementType.SolidBlock:
                        scene.Add(new SolidBlock(new Vector2(elem.X, elem.Y), elem.Width, elem.Height, blockCol));
                        break;

                    case ElementType.Platform:
                        if (elem.EndX != 0 || elem.EndY != 0)
                        {
                            scene.Add(new MovingPlatform(new Vector2(elem.X, elem.Y), new Vector2(elem.EndX, elem.EndY), elem.Width, elem.Height, elem.Speed > 0 ? elem.Speed : 40f));
                        }
                        else
                        {
                            scene.Add(new SolidBlock(new Vector2(elem.X, elem.Y), elem.Width, elem.Height, platformCol));
                        }
                        break;

                    case ElementType.Spike:
                        scene.Add(new SpikeHazard(new Vector2(elem.X, elem.Y), elem.Width));
                        break;

                    case ElementType.Spring:
                        scene.Add(new SpringPad(new Vector2(elem.X, elem.Y)));
                        break;

                    case ElementType.Gem:
                        scene.Add(new Gem(new Vector2(elem.X, elem.Y)));
                        break;

                    case ElementType.Slime:
                        scene.Add(new SlimeEnemy(new Vector2(elem.X, elem.Y)));
                        break;

                    case ElementType.Flag:
                        scene.Add(new GoalFlag(new Vector2(elem.X, elem.Y)));
                        break;
                }
            }

            scene.Add(player);
            scene.Camera.Target = player;
            return (scene, player);
        }
    }

    #endregion

    #region Scene System

    public class Scene
    {
        public string Name { get; }
        public List<Entity> Entities { get; } = new List<Entity>();
        public PixelCamera Camera { get; }
        public ParticleSystem Particles { get; }

        public Scene(string name, int virtualWidth, int virtualHeight)
        {
            Name = name;
            Camera = new PixelCamera(virtualWidth, virtualHeight);
            Particles = new ParticleSystem();
        }

        public void Add(Entity entity) => Entities.Add(entity);

        public void Update(float dt)
        {
            for (int i = 0; i < Entities.Count; i++)
            {
                if (Entities[i].IsActive)
                    Entities[i].Update(dt, this);
            }

            Entities.RemoveAll(e => e.MarkedForRemoval);
            Particles.Update(dt);
            Camera.Update();
        }

        public void DrawBackground()
        {
            float bgScroll1 = Camera.Position.X * 0.2f;
            float bgScroll2 = Camera.Position.X * 0.4f;

            for (int x = -100; x < 800; x += 80)
            {
                float drawX1 = x - (bgScroll1 % 80);
                Raylib.DrawTriangle(
                    new Vector2(drawX1, 180),
                    new Vector2(drawX1 + 100, 180),
                    new Vector2(drawX1 + 50, 80),
                    new RayColor(24, 28, 42, 255)
                );
            }

            for (int x = -100; x < 800; x += 60)
            {
                float drawX2 = x - (bgScroll2 % 60);
                Raylib.DrawTriangle(
                    new Vector2(drawX2, 180),
                    new Vector2(drawX2 + 70, 180),
                    new Vector2(drawX2 + 35, 110),
                    new RayColor(34, 40, 58, 255)
                );
            }
        }

        public void Draw()
        {
            DrawBackground();

            foreach (var entity in Entities)
            {
                if (entity.IsActive)
                    entity.Draw(Camera);
            }

            Particles.Draw(Camera);
        }
    }

    #endregion

    #region Standard Level Builder

    public static class LevelBuilder
    {
        public const int TotalLevels = 35;

        public static (Scene Scene, Player Player) BuildLevel(int levelIndex, int width, int height, int carryScore, int carryLives)
        {
            var scene = new Scene($"Level_{levelIndex}", width, height);
            Player player;

            RayColor blockCol = new RayColor(50, 60, 80, 255);
            RayColor altCol = new RayColor(65, 80, 105, 255);

            switch (levelIndex)
            {
                case 1:
                    scene.Add(new SolidBlock(new Vector2(-30, 160), 500, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(-30, 0), 20, 200, blockCol));
                    scene.Add(new SolidBlock(new Vector2(70, 130), 40, 10, altCol));
                    scene.Add(new SolidBlock(new Vector2(130, 105), 45, 10, altCol));
                    scene.Add(new SolidBlock(new Vector2(200, 80), 50, 10, altCol));
                    scene.Add(new SolidBlock(new Vector2(280, 55), 70, 12, altCol));

                    scene.Add(new Gem(new Vector2(85, 110)));
                    scene.Add(new Gem(new Vector2(145, 85)));
                    scene.Add(new Gem(new Vector2(215, 60)));
                    scene.Add(new Gem(new Vector2(300, 35)));

                    scene.Add(new GoalFlag(new Vector2(330, 25)));
                    player = new Player(new Vector2(20, 130));
                    break;

                case 2:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 100, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(120, 160), 60, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(220, 160), 60, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(320, 160), 100, 40, blockCol));

                    scene.Add(new SpikeHazard(new Vector2(80, 185), 40));
                    scene.Add(new SpikeHazard(new Vector2(180, 185), 40));
                    scene.Add(new SpikeHazard(new Vector2(280, 185), 40));

                    scene.Add(new Gem(new Vector2(145, 140)));
                    scene.Add(new Gem(new Vector2(245, 140)));

                    scene.Add(new GoalFlag(new Vector2(380, 130)));
                    player = new Player(new Vector2(20, 130));
                    break;

                case 3:
                    scene.Add(new SolidBlock(new Vector2(-30, 160), 500, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(80, 130), 40, 10, altCol));
                    scene.Add(new SolidBlock(new Vector2(170, 130), 40, 10, altCol));
                    scene.Add(new SolidBlock(new Vector2(260, 130), 40, 10, altCol));

                    scene.Add(new SlimeEnemy(new Vector2(110, 148)));
                    scene.Add(new SlimeEnemy(new Vector2(210, 148), -1f));
                    scene.Add(new SlimeEnemy(new Vector2(300, 148)));

                    scene.Add(new Gem(new Vector2(95, 110)));
                    scene.Add(new Gem(new Vector2(185, 110)));
                    scene.Add(new Gem(new Vector2(275, 110)));

                    scene.Add(new GoalFlag(new Vector2(400, 130)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 4:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 100, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(60, 154)));

                    scene.Add(new SolidBlock(new Vector2(100, 70), 50, 10, altCol));
                    scene.Add(new SpringPad(new Vector2(130, 64)));

                    scene.Add(new SolidBlock(new Vector2(190, 30), 60, 10, altCol));
                    scene.Add(new SolidBlock(new Vector2(280, 90), 80, 10, altCol));

                    scene.Add(new SpikeHazard(new Vector2(100, 185), 200));

                    scene.Add(new Gem(new Vector2(115, 45)));
                    scene.Add(new Gem(new Vector2(210, 10)));
                    scene.Add(new Gem(new Vector2(240, 10)));

                    scene.Add(new GoalFlag(new Vector2(330, 60)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 5:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 70, 40, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(50, 180), 240));

                    scene.Add(new MovingPlatform(new Vector2(60, 150), new Vector2(240, 150), 32, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(290, 160), 90, 40, blockCol));

                    scene.Add(new Gem(new Vector2(120, 125)));
                    scene.Add(new Gem(new Vector2(170, 125)));
                    scene.Add(new Gem(new Vector2(220, 125)));

                    scene.Add(new GoalFlag(new Vector2(340, 130)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 6:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 80, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(80, 150), new Vector2(80, 50), 30, 8, 40f));

                    scene.Add(new SolidBlock(new Vector2(130, 50), 40, 130, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(190, 50), new Vector2(190, 150), 30, 8, 40f));

                    scene.Add(new SolidBlock(new Vector2(240, 160), 90, 40, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(60, 185), 180));

                    scene.Add(new Gem(new Vector2(88, 30)));
                    scene.Add(new Gem(new Vector2(145, 30)));
                    scene.Add(new Gem(new Vector2(198, 30)));

                    scene.Add(new GoalFlag(new Vector2(290, 130)));
                    player = new Player(new Vector2(15, 130));
                    break;

                case 7:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 480, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(60, 125), 45, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(140, 100), 50, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(230, 75), 50, 8, altCol));

                    scene.Add(new SlimeEnemy(new Vector2(70, 110)));
                    scene.Add(new SlimeEnemy(new Vector2(155, 85)));
                    scene.Add(new SlimeEnemy(new Vector2(245, 60)));

                    scene.Add(new SpikeHazard(new Vector2(60, 152), 220));

                    scene.Add(new SolidBlock(new Vector2(320, 75), 80, 10, altCol));
                    scene.Add(new GoalFlag(new Vector2(370, 45)));

                    scene.Add(new Gem(new Vector2(80, 95)));
                    scene.Add(new Gem(new Vector2(165, 70)));
                    scene.Add(new Gem(new Vector2(255, 45)));

                    player = new Player(new Vector2(10, 130));
                    break;

                case 8:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(20, 154)));

                    scene.Add(new SolidBlock(new Vector2(100, 130), 24, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(104, 124)));

                    scene.Add(new SolidBlock(new Vector2(180, 100), 24, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(184, 94)));

                    scene.Add(new SolidBlock(new Vector2(260, 70), 24, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(264, 64)));

                    scene.Add(new SolidBlock(new Vector2(330, 50), 70, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 300));

                    scene.Add(new Gem(new Vector2(60, 80)));
                    scene.Add(new Gem(new Vector2(140, 55)));
                    scene.Add(new Gem(new Vector2(220, 30)));

                    scene.Add(new GoalFlag(new Vector2(370, 20)));
                    player = new Player(new Vector2(0, 130));
                    break;

                case 9:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(60, 140), new Vector2(140, 140), 30, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(160, 120), 40, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(175, 105)));

                    scene.Add(new MovingPlatform(new Vector2(220, 100), new Vector2(300, 100), 30, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(320, 80), 70, 12, blockCol));

                    scene.Add(new SpikeHazard(new Vector2(40, 185), 300));

                    scene.Add(new Gem(new Vector2(100, 110)));
                    scene.Add(new Gem(new Vector2(175, 90)));
                    scene.Add(new Gem(new Vector2(260, 70)));

                    scene.Add(new GoalFlag(new Vector2(360, 50)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 10:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(20, 154)));
                    scene.Add(new MovingPlatform(new Vector2(80, 90), new Vector2(140, 90), 30, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(160, 80), 35, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(170, 65)));
                    scene.Add(new SpringPad(new Vector2(175, 74)));
                    scene.Add(new MovingPlatform(new Vector2(220, 45), new Vector2(220, 120), 30, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(280, 40), 90, 12, new RayColor(85, 110, 140, 255)));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 260));
                    scene.Add(new Gem(new Vector2(50, 60)));
                    scene.Add(new Gem(new Vector2(110, 50)));
                    scene.Add(new Gem(new Vector2(175, 20)));
                    scene.Add(new Gem(new Vector2(235, 15)));
                    scene.Add(new GoalFlag(new Vector2(340, 10)));
                    player = new Player(new Vector2(0, 130));
                    break;

                // ===== LEVELS 11-20 =====
                case 11:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 80, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(30, 154)));
                    scene.Add(new SolidBlock(new Vector2(90, 110), 40, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(100, 104)));
                    scene.Add(new SolidBlock(new Vector2(160, 70), 40, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(170, 64)));
                    scene.Add(new SolidBlock(new Vector2(240, 40), 50, 10, altCol));
                    scene.Add(new SpikeHazard(new Vector2(60, 185), 220));
                    scene.Add(new Gem(new Vector2(105, 90)));
                    scene.Add(new Gem(new Vector2(175, 50)));
                    scene.Add(new Gem(new Vector2(255, 20)));
                    scene.Add(new GoalFlag(new Vector2(270, 10)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 12:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 70, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(60, 150), new Vector2(180, 150), 28, 8, 50f));
                    scene.Add(new MovingPlatform(new Vector2(200, 120), new Vector2(320, 120), 28, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(340, 110), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(50, 185), 300));
                    scene.Add(new Gem(new Vector2(100, 130)));
                    scene.Add(new Gem(new Vector2(250, 100)));
                    scene.Add(new GoalFlag(new Vector2(370, 80)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 13:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 420, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(50, 130), 30, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(120, 110), 30, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(190, 90), 30, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(260, 70), 30, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(60, 148)));
                    scene.Add(new SlimeEnemy(new Vector2(130, 148), -1f));
                    scene.Add(new SlimeEnemy(new Vector2(200, 148)));
                    scene.Add(new SlimeEnemy(new Vector2(270, 148), -1f));
                    scene.Add(new Gem(new Vector2(60, 110)));
                    scene.Add(new Gem(new Vector2(130, 90)));
                    scene.Add(new Gem(new Vector2(200, 70)));
                    scene.Add(new Gem(new Vector2(270, 50)));
                    scene.Add(new GoalFlag(new Vector2(340, 130)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 14:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(50, 150), new Vector2(50, 40), 32, 8, 35f));
                    scene.Add(new SolidBlock(new Vector2(100, 50), 50, 10, altCol));
                    scene.Add(new MovingPlatform(new Vector2(170, 50), new Vector2(170, 140), 32, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(220, 140), 80, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 200));
                    scene.Add(new Gem(new Vector2(60, 30)));
                    scene.Add(new Gem(new Vector2(115, 30)));
                    scene.Add(new Gem(new Vector2(180, 30)));
                    scene.Add(new GoalFlag(new Vector2(260, 110)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 15:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(70, 160), 40, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(150, 160), 40, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(230, 160), 40, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(310, 160), 80, 40, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 30));
                    scene.Add(new SpikeHazard(new Vector2(120, 185), 30));
                    scene.Add(new SpikeHazard(new Vector2(200, 185), 30));
                    scene.Add(new SpikeHazard(new Vector2(280, 185), 30));
                    scene.Add(new Gem(new Vector2(85, 140)));
                    scene.Add(new Gem(new Vector2(165, 140)));
                    scene.Add(new Gem(new Vector2(245, 140)));
                    scene.Add(new GoalFlag(new Vector2(350, 130)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 16:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(50, 140), new Vector2(120, 80), 28, 8, 40f));
                    scene.Add(new MovingPlatform(new Vector2(140, 70), new Vector2(220, 130), 28, 8, 45f));
                    scene.Add(new MovingPlatform(new Vector2(240, 120), new Vector2(300, 50), 28, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(320, 50), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 280));
                    scene.Add(new Gem(new Vector2(80, 100)));
                    scene.Add(new Gem(new Vector2(180, 90)));
                    scene.Add(new Gem(new Vector2(270, 70)));
                    scene.Add(new GoalFlag(new Vector2(350, 20)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 17:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 70, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(25, 154)));
                    scene.Add(new SolidBlock(new Vector2(80, 100), 35, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(90, 94)));
                    scene.Add(new SolidBlock(new Vector2(140, 55), 35, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(150, 49)));
                    scene.Add(new SolidBlock(new Vector2(200, 25), 40, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(270, 80), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(50, 185), 250));
                    scene.Add(new Gem(new Vector2(95, 80)));
                    scene.Add(new Gem(new Vector2(155, 35)));
                    scene.Add(new Gem(new Vector2(215, 5)));
                    scene.Add(new GoalFlag(new Vector2(300, 50)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 18:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 100, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(100, 120), 40, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(160, 90), 40, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(220, 60), 40, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(100, 160), 200, 40, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(140, 185), 120));
                    scene.Add(new SlimeEnemy(new Vector2(180, 148)));
                    scene.Add(new Gem(new Vector2(115, 100)));
                    scene.Add(new Gem(new Vector2(175, 70)));
                    scene.Add(new Gem(new Vector2(235, 40)));
                    scene.Add(new GoalFlag(new Vector2(300, 130)));
                    player = new Player(new Vector2(10, 130));
                    break;

                case 19:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(50, 150), new Vector2(50, 100), 30, 8, 30f));
                    scene.Add(new MovingPlatform(new Vector2(100, 100), new Vector2(100, 50), 30, 8, 35f));
                    scene.Add(new MovingPlatform(new Vector2(160, 50), new Vector2(160, 110), 30, 8, 40f));
                    scene.Add(new MovingPlatform(new Vector2(220, 110), new Vector2(220, 40), 30, 8, 35f));
                    scene.Add(new SolidBlock(new Vector2(280, 40), 70, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 260));
                    scene.Add(new Gem(new Vector2(55, 80)));
                    scene.Add(new Gem(new Vector2(115, 40)));
                    scene.Add(new Gem(new Vector2(175, 70)));
                    scene.Add(new Gem(new Vector2(235, 30)));
                    scene.Add(new GoalFlag(new Vector2(320, 10)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 20:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 80, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(30, 154)));
                    scene.Add(new MovingPlatform(new Vector2(90, 120), new Vector2(160, 80), 28, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(180, 70), 40, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(190, 55)));
                    scene.Add(new MovingPlatform(new Vector2(240, 70), new Vector2(300, 40), 28, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(320, 40), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(50, 185), 280));
                    scene.Add(new Gem(new Vector2(110, 100)));
                    scene.Add(new Gem(new Vector2(195, 50)));
                    scene.Add(new Gem(new Vector2(270, 40)));
                    scene.Add(new GoalFlag(new Vector2(350, 10)));
                    player = new Player(new Vector2(5, 130));
                    break;

                // ===== LEVELS 21-30 =====
                case 21:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(60, 140), 24, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(110, 120), 24, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(160, 100), 24, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(210, 80), 24, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(260, 60), 24, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(310, 40), 50, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 280));
                    scene.Add(new Gem(new Vector2(68, 120)));
                    scene.Add(new Gem(new Vector2(168, 80)));
                    scene.Add(new Gem(new Vector2(268, 40)));
                    scene.Add(new GoalFlag(new Vector2(340, 10)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 22:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(50, 150), new Vector2(150, 150), 30, 8, 50f));
                    scene.Add(new SpikeHazard(new Vector2(80, 185), 40));
                    scene.Add(new MovingPlatform(new Vector2(180, 130), new Vector2(280, 130), 30, 8, 45f));
                    scene.Add(new SpikeHazard(new Vector2(200, 185), 40));
                    scene.Add(new SolidBlock(new Vector2(300, 120), 70, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 40));
                    scene.Add(new Gem(new Vector2(90, 130)));
                    scene.Add(new Gem(new Vector2(220, 110)));
                    scene.Add(new GoalFlag(new Vector2(340, 90)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 23:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 420, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(40, 130), 50, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(110, 100), 50, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(180, 70), 50, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(250, 40), 50, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(50, 115)));
                    scene.Add(new SlimeEnemy(new Vector2(120, 85), -1f));
                    scene.Add(new SlimeEnemy(new Vector2(190, 55)));
                    scene.Add(new SlimeEnemy(new Vector2(260, 25), -1f));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 280));
                    scene.Add(new Gem(new Vector2(55, 110)));
                    scene.Add(new Gem(new Vector2(125, 80)));
                    scene.Add(new Gem(new Vector2(195, 50)));
                    scene.Add(new Gem(new Vector2(265, 20)));
                    scene.Add(new GoalFlag(new Vector2(330, 130)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 24:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(40, 150), new Vector2(40, 30), 28, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(90, 40), 40, 8, altCol));
                    scene.Add(new MovingPlatform(new Vector2(150, 40), new Vector2(150, 140), 28, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(200, 140), 40, 8, altCol));
                    scene.Add(new MovingPlatform(new Vector2(260, 140), new Vector2(260, 40), 28, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(310, 40), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(30, 185), 290));
                    scene.Add(new Gem(new Vector2(50, 20)));
                    scene.Add(new Gem(new Vector2(160, 20)));
                    scene.Add(new Gem(new Vector2(270, 20)));
                    scene.Add(new GoalFlag(new Vector2(340, 10)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 25:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(20, 154)));
                    scene.Add(new SolidBlock(new Vector2(80, 100), 30, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(88, 94)));
                    scene.Add(new SolidBlock(new Vector2(140, 55), 30, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(148, 49)));
                    scene.Add(new SolidBlock(new Vector2(200, 30), 40, 8, altCol));
                    scene.Add(new SpikeHazard(new Vector2(50, 185), 200));
                    scene.Add(new SolidBlock(new Vector2(280, 80), 70, 12, blockCol));
                    scene.Add(new Gem(new Vector2(90, 80)));
                    scene.Add(new Gem(new Vector2(150, 35)));
                    scene.Add(new Gem(new Vector2(210, 10)));
                    scene.Add(new GoalFlag(new Vector2(310, 50)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 26:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(50, 150), new Vector2(120, 90), 26, 8, 40f));
                    scene.Add(new MovingPlatform(new Vector2(140, 80), new Vector2(210, 140), 26, 8, 45f));
                    scene.Add(new MovingPlatform(new Vector2(230, 130), new Vector2(300, 50), 26, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(320, 50), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 280));
                    scene.Add(new Gem(new Vector2(80, 110)));
                    scene.Add(new Gem(new Vector2(170, 100)));
                    scene.Add(new Gem(new Vector2(260, 80)));
                    scene.Add(new GoalFlag(new Vector2(350, 20)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 27:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 80, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(80, 130), 40, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(90, 115)));
                    scene.Add(new SolidBlock(new Vector2(150, 100), 40, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(160, 85), -1f));
                    scene.Add(new SolidBlock(new Vector2(220, 70), 40, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(230, 55)));
                    scene.Add(new SolidBlock(new Vector2(290, 50), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(50, 185), 260));
                    scene.Add(new Gem(new Vector2(95, 110)));
                    scene.Add(new Gem(new Vector2(165, 80)));
                    scene.Add(new Gem(new Vector2(235, 50)));
                    scene.Add(new GoalFlag(new Vector2(320, 20)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 28:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(15, 154)));
                    scene.Add(new MovingPlatform(new Vector2(60, 100), new Vector2(60, 40), 28, 8, 35f));
                    scene.Add(new SolidBlock(new Vector2(110, 40), 35, 8, altCol));
                    scene.Add(new SpringPad(new Vector2(120, 34)));
                    scene.Add(new MovingPlatform(new Vector2(170, 30), new Vector2(170, 100), 28, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(220, 100), 40, 8, altCol));
                    scene.Add(new MovingPlatform(new Vector2(280, 90), new Vector2(280, 30), 28, 8, 35f));
                    scene.Add(new SolidBlock(new Vector2(330, 30), 50, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(30, 185), 300));
                    scene.Add(new Gem(new Vector2(70, 30)));
                    scene.Add(new Gem(new Vector2(180, 20)));
                    scene.Add(new Gem(new Vector2(290, 20)));
                    scene.Add(new GoalFlag(new Vector2(350, 0)));
                    player = new Player(new Vector2(0, 130));
                    break;

                case 29:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(55, 145), 18, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(95, 125), 18, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(135, 105), 18, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(175, 85), 18, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(215, 65), 18, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(255, 45), 18, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(300, 35), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 280));
                    scene.Add(new Gem(new Vector2(60, 125)));
                    scene.Add(new Gem(new Vector2(140, 85)));
                    scene.Add(new Gem(new Vector2(220, 45)));
                    scene.Add(new GoalFlag(new Vector2(330, 5)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 30:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 60, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(20, 154)));
                    scene.Add(new MovingPlatform(new Vector2(70, 110), new Vector2(130, 70), 26, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(150, 60), 30, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(155, 45)));
                    scene.Add(new MovingPlatform(new Vector2(200, 60), new Vector2(260, 100), 26, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(280, 50), 50, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(40, 185), 260));
                    scene.Add(new Gem(new Vector2(90, 80)));
                    scene.Add(new Gem(new Vector2(160, 40)));
                    scene.Add(new Gem(new Vector2(230, 70)));
                    scene.Add(new GoalFlag(new Vector2(310, 20)));
                    player = new Player(new Vector2(5, 130));
                    break;

                // ===== LEVELS 31-35 =====
                case 31:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(40, 150), new Vector2(100, 150), 30, 8, 60f));
                    scene.Add(new MovingPlatform(new Vector2(120, 130), new Vector2(180, 130), 30, 8, 60f));
                    scene.Add(new MovingPlatform(new Vector2(200, 110), new Vector2(260, 110), 30, 8, 60f));
                    scene.Add(new SolidBlock(new Vector2(280, 100), 70, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(30, 185), 280));
                    scene.Add(new Gem(new Vector2(60, 130)));
                    scene.Add(new Gem(new Vector2(140, 110)));
                    scene.Add(new Gem(new Vector2(220, 90)));
                    scene.Add(new GoalFlag(new Vector2(320, 70)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 32:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new MovingPlatform(new Vector2(40, 150), new Vector2(40, 20), 26, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(90, 30), 40, 8, altCol));
                    scene.Add(new MovingPlatform(new Vector2(150, 30), new Vector2(150, 140), 26, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(200, 140), 40, 8, altCol));
                    scene.Add(new MovingPlatform(new Vector2(260, 140), new Vector2(260, 30), 26, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(310, 30), 60, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(30, 185), 290));
                    scene.Add(new Gem(new Vector2(50, 10)));
                    scene.Add(new Gem(new Vector2(160, 10)));
                    scene.Add(new Gem(new Vector2(270, 10)));
                    scene.Add(new GoalFlag(new Vector2(340, 0)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 33:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 420, 40, blockCol));
                    scene.Add(new SolidBlock(new Vector2(40, 135), 35, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(100, 115), 35, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(160, 95), 35, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(220, 75), 35, 8, altCol));
                    scene.Add(new SolidBlock(new Vector2(280, 55), 35, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(50, 148)));
                    scene.Add(new SlimeEnemy(new Vector2(110, 148), -1f));
                    scene.Add(new SlimeEnemy(new Vector2(170, 148)));
                    scene.Add(new SlimeEnemy(new Vector2(230, 148), -1f));
                    scene.Add(new SlimeEnemy(new Vector2(290, 148)));
                    scene.Add(new Gem(new Vector2(50, 115)));
                    scene.Add(new Gem(new Vector2(110, 95)));
                    scene.Add(new Gem(new Vector2(170, 75)));
                    scene.Add(new Gem(new Vector2(230, 55)));
                    scene.Add(new Gem(new Vector2(290, 35)));
                    scene.Add(new GoalFlag(new Vector2(350, 130)));
                    player = new Player(new Vector2(5, 130));
                    break;

                case 34:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(15, 154)));
                    scene.Add(new MovingPlatform(new Vector2(60, 110), new Vector2(110, 60), 24, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(130, 50), 28, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(135, 35)));
                    scene.Add(new SpringPad(new Vector2(140, 44)));
                    scene.Add(new MovingPlatform(new Vector2(180, 40), new Vector2(240, 90), 24, 8, 45f));
                    scene.Add(new SolidBlock(new Vector2(260, 40), 30, 8, altCol));
                    scene.Add(new MovingPlatform(new Vector2(300, 50), new Vector2(300, 20), 24, 8, 30f));
                    scene.Add(new SolidBlock(new Vector2(340, 20), 50, 12, blockCol));
                    scene.Add(new SpikeHazard(new Vector2(30, 185), 310));
                    scene.Add(new Gem(new Vector2(80, 70)));
                    scene.Add(new Gem(new Vector2(145, 30)));
                    scene.Add(new Gem(new Vector2(210, 50)));
                    scene.Add(new Gem(new Vector2(270, 20)));
                    scene.Add(new GoalFlag(new Vector2(360, 0)));
                    player = new Player(new Vector2(0, 130));
                    break;

                case 35:
                    scene.Add(new SolidBlock(new Vector2(-20, 160), 50, 40, blockCol));
                    scene.Add(new SpringPad(new Vector2(10, 154)));
                    scene.Add(new MovingPlatform(new Vector2(50, 120), new Vector2(50, 40), 24, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(90, 40), 30, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(95, 25)));
                    scene.Add(new SpringPad(new Vector2(100, 34)));
                    scene.Add(new MovingPlatform(new Vector2(140, 30), new Vector2(200, 80), 24, 8, 40f));
                    scene.Add(new SolidBlock(new Vector2(220, 70), 28, 8, altCol));
                    scene.Add(new SlimeEnemy(new Vector2(225, 55), -1f));
                    scene.Add(new MovingPlatform(new Vector2(260, 70), new Vector2(260, 20), 24, 8, 35f));
                    scene.Add(new SolidBlock(new Vector2(300, 20), 30, 8, altCol));
                    scene.Add(new MovingPlatform(new Vector2(340, 30), new Vector2(340, 10), 24, 8, 25f));
                    scene.Add(new SolidBlock(new Vector2(370, 10), 50, 12, new RayColor(100, 130, 170, 255)));
                    scene.Add(new SpikeHazard(new Vector2(30, 185), 350));
                    scene.Add(new Gem(new Vector2(60, 30)));
                    scene.Add(new Gem(new Vector2(110, 20)));
                    scene.Add(new Gem(new Vector2(170, 40)));
                    scene.Add(new Gem(new Vector2(230, 50)));
                    scene.Add(new Gem(new Vector2(280, 10)));
                    scene.Add(new Gem(new Vector2(350, 0)));
                    scene.Add(new GoalFlag(new Vector2(390, -20)));
                    player = new Player(new Vector2(0, 130));
                    break;

                default:
                    player = new Player(new Vector2(20, 100));
                    break;
            }

            player.Score = carryScore;
            player.Lives = carryLives;

            scene.Add(player);
            scene.Camera.Target = player;

            return (scene, player);
        }
    }

    #endregion

    #region Engine Host & App

    public enum GameState
    {
        MainMenu,
        LevelSelect,
        CustomBrowser,
        LevelEditor,
        Playing,
        LevelComplete,
        GameOver,
        GameWon
    }

    public class PixelApp
    {
        public const int VirtualWidth = 320;
        public const int VirtualHeight = 180;
        public const int WindowWidth = 1280;
        public const int WindowHeight = 720;

        private VirtualCanvas? _canvas;
        private Scene? _activeScene;
        private Player? _player;

        private GameState _state = GameState.MainMenu;
        private int _currentLevel = 1;
        private int _menuSelection = 0;
        private int _levelSelectIndex = 1;
        private bool _isCustomLevelActive = false;
        private string _activeCustomPath = "";
        private bool _showDebug = false;

        // Custom Level Browser State
        private List<string> _customLevelFiles = new List<string>();
        private int _browserSelectedIndex = 0;

        // In-game Level Editor State
        private CustomLevelData _editingLevel = new CustomLevelData();
        private ElementType _editorSelectedTool = ElementType.SolidBlock;
        private Vector2 _editorCameraPos = Vector2.Zero;
        private int _editorBlockWidth = 32;
        private int _editorBlockHeight = 16;
        private string _editorStatusMsg = "";
        private float _editorStatusTimer = 0f;

        public void Run()
        {
            Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint);
            Raylib.InitWindow(WindowWidth, WindowHeight, $"{EngineInfo.Title} v{EngineInfo.Version} - [{EngineInfo.Studio}]");
            Raylib.SetTargetFPS(60);
            Raylib.SetExitKey(KeyboardKey.Null); // Esc is our menu key, not a quit key

            SoundManager.Load();

            _canvas = new VirtualCanvas(VirtualWidth, VirtualHeight);
            CustomLevelManager.EnsureDirectoryAndSamples();

            while (!Raylib.WindowShouldClose())
            {
                float dt = MathF.Min(Raylib.GetFrameTime(), 0.04f);
                Time.DeltaTime = dt;
                Time.TotalTime += dt;

                Update(dt);

                _canvas.Begin();
                Draw();
                if (_showDebug) DrawDebugHUD();
                _canvas.End();

                Raylib.BeginDrawing();
                Raylib.ClearBackground(RayColor.Black);
                _canvas.DrawToWindow(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
                Raylib.EndDrawing();
            }

            _canvas.Unload();
            SoundManager.Unload();
            Raylib.CloseWindow();
        }

        private void StartStandardLevel(int level, int carryScore = 0, int carryLives = 3)
        {
            _isCustomLevelActive = false;
            _currentLevel = level;
            var build = LevelBuilder.BuildLevel(_currentLevel, VirtualWidth, VirtualHeight, carryScore, carryLives);
            _activeScene = build.Scene;
            _player = build.Player;
            SoundManager.PlayBossMusic();
            _state = GameState.Playing;
        }

        private void StartCustomLevel(string path, int carryScore = 0, int carryLives = 3)
        {
            _isCustomLevelActive = true;
            _activeCustomPath = path;
            var data = CustomLevelData.LoadFromFile(path);
            var build = CustomLevelManager.BuildFromCustomData(data, VirtualWidth, VirtualHeight, carryScore, carryLives);
            _activeScene = build.Scene;
            _player = build.Player;
            SoundManager.PlayBossMusic();
            _state = GameState.Playing;
        }

        private void Update(float dt)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.F3)) _showDebug = !_showDebug;

            switch (_state)
            {
                case GameState.MainMenu:
                    UpdateMainMenu();
                    break;

                case GameState.LevelSelect:
                    UpdateLevelSelect();
                    break;

                case GameState.CustomBrowser:
                    UpdateCustomBrowser();
                    break;

                case GameState.LevelEditor:
                    UpdateLevelEditor(dt);
                    break;

                case GameState.Playing:
                    UpdatePlaying(dt);
                    break;

                case GameState.LevelComplete:
                    UpdateLevelComplete();
                    break;

                case GameState.GameOver:
                    UpdateGameOver();
                    break;

                case GameState.GameWon:
                    UpdateGameWon();
                    break;
            }
        }

        #region State Updates

        private void UpdateMainMenu()
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W)) _menuSelection = (_menuSelection - 1 + 3) % 3;
            if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S)) _menuSelection = (_menuSelection + 1) % 3;

            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                if (_menuSelection == 0)
                {
                    StartStandardLevel(1, 0, 3);
                }
                else if (_menuSelection == 1)
                {
                    _state = GameState.LevelSelect;
                }
                else if (_menuSelection == 2)
                {
                    _customLevelFiles = CustomLevelManager.GetLevelFiles();
                    _browserSelectedIndex = 0;
                    _state = GameState.CustomBrowser;
                }
            }
        }

        private void UpdateLevelSelect()
        {
            const int cols = 7;

            if (Raylib.IsKeyPressed(KeyboardKey.Left) || Raylib.IsKeyPressed(KeyboardKey.A))
                _levelSelectIndex = Math.Max(1, _levelSelectIndex - 1);
            if (Raylib.IsKeyPressed(KeyboardKey.Right) || Raylib.IsKeyPressed(KeyboardKey.D))
                _levelSelectIndex = Math.Min(LevelBuilder.TotalLevels, _levelSelectIndex + 1);
            if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
                _levelSelectIndex = Math.Max(1, _levelSelectIndex - cols);
            if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
                _levelSelectIndex = Math.Min(LevelBuilder.TotalLevels, _levelSelectIndex + cols);

            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                StartStandardLevel(_levelSelectIndex, 0, 3);
            }

            if (Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.Backspace))
            {
                _state = GameState.MainMenu;
            }
        }

        private void UpdateCustomBrowser()
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Up) || Raylib.IsKeyPressed(KeyboardKey.W))
                _browserSelectedIndex = Math.Max(0, _browserSelectedIndex - 1);

            if (Raylib.IsKeyPressed(KeyboardKey.Down) || Raylib.IsKeyPressed(KeyboardKey.S))
                _browserSelectedIndex = Math.Min(Math.Max(0, _customLevelFiles.Count - 1), _browserSelectedIndex + 1);

            // Play Selected
            if ((Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space)) && _customLevelFiles.Count > 0)
            {
                StartCustomLevel(_customLevelFiles[_browserSelectedIndex]);
            }

            // Edit Selected
            if (Raylib.IsKeyPressed(KeyboardKey.E) && _customLevelFiles.Count > 0)
            {
                _activeCustomPath = _customLevelFiles[_browserSelectedIndex];
                _editingLevel = CustomLevelData.LoadFromFile(_activeCustomPath);
                _editorCameraPos = Vector2.Zero;
                _state = GameState.LevelEditor;
            }

            // Create New Level
            if (Raylib.IsKeyPressed(KeyboardKey.N))
            {
                string newFileName = $"custom_level_{DateTime.Now:MMdd_HHmmss}.json";
                _activeCustomPath = Path.Combine(CustomLevelManager.LevelsDirectory, newFileName);
                _editingLevel = new CustomLevelData
                {
                    Title = "My Custom Level",
                    Author = "Player",
                    SpawnX = 20,
                    SpawnY = 120,
                    Elements = new List<LevelElementData>
                    {
                        new LevelElementData { Type = ElementType.SolidBlock, X = -20, Y = 160, Width = 360, Height = 30 }
                    }
                };
                _editingLevel.SaveToFile(_activeCustomPath);
                _customLevelFiles = CustomLevelManager.GetLevelFiles();
                _state = GameState.LevelEditor;
            }

            if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                _state = GameState.MainMenu;
            }
        }

        private void UpdateLevelEditor(float dt)
        {
            if (_editorStatusTimer > 0) _editorStatusTimer -= dt;

            // Camera Navigation
            float camSpeed = 160f * dt;
            if (Raylib.IsKeyDown(KeyboardKey.Left) || Raylib.IsKeyDown(KeyboardKey.A)) _editorCameraPos.X -= camSpeed;
            if (Raylib.IsKeyDown(KeyboardKey.Right) || Raylib.IsKeyDown(KeyboardKey.D)) _editorCameraPos.X += camSpeed;
            if (Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.W)) _editorCameraPos.Y -= camSpeed;
            if (Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.S)) _editorCameraPos.Y += camSpeed;

            // Tool switching (1 through 8)
            if (Raylib.IsKeyPressed(KeyboardKey.One)) _editorSelectedTool = ElementType.SolidBlock;
            if (Raylib.IsKeyPressed(KeyboardKey.Two)) _editorSelectedTool = ElementType.Platform;
            if (Raylib.IsKeyPressed(KeyboardKey.Three)) _editorSelectedTool = ElementType.Spike;
            if (Raylib.IsKeyPressed(KeyboardKey.Four)) _editorSelectedTool = ElementType.Spring;
            if (Raylib.IsKeyPressed(KeyboardKey.Five)) _editorSelectedTool = ElementType.Gem;
            if (Raylib.IsKeyPressed(KeyboardKey.Six)) _editorSelectedTool = ElementType.Slime;
            if (Raylib.IsKeyPressed(KeyboardKey.Seven)) _editorSelectedTool = ElementType.Flag;
            if (Raylib.IsKeyPressed(KeyboardKey.Eight)) _editorSelectedTool = ElementType.PlayerSpawn;

            // Mouse wheel tool cycle
            float wheel = Raylib.GetMouseWheelMove();
            if (wheel != 0)
            {
                int nextTool = ((int)_editorSelectedTool + (wheel > 0 ? 1 : -1) + 8) % 8;
                _editorSelectedTool = (ElementType)nextTool;
            }

            // Mouse interaction with virtual canvas
            Vector2 mouseWindowPos = Raylib.GetMousePosition();
            Vector2 mouseVirtualPos = _canvas!.WindowToVirtual(mouseWindowPos, Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
            Vector2 mouseWorldPos = mouseVirtualPos + _editorCameraPos;

            // Snap to 8x8 Grid
            float snapX = MathF.Floor(mouseWorldPos.X / 8f) * 8f;
            float snapY = MathF.Floor(mouseWorldPos.Y / 8f) * 8f;

            // Place Element
            if (Raylib.IsMouseButtonPressed(MouseButton.Left) && mouseVirtualPos.Y > 20)
            {
                if (_editorSelectedTool == ElementType.PlayerSpawn)
                {
                    _editingLevel.SpawnX = snapX;
                    _editingLevel.SpawnY = snapY;
                    SetEditorStatus("Player Spawn Set!");
                }
                else
                {
                    var newElem = new LevelElementData
                    {
                        Type = _editorSelectedTool,
                        X = snapX,
                        Y = snapY,
                        Width = (_editorSelectedTool == ElementType.SolidBlock || _editorSelectedTool == ElementType.Platform) ? _editorBlockWidth : 16,
                        Height = (_editorSelectedTool == ElementType.SolidBlock) ? _editorBlockHeight : 8
                    };
                    _editingLevel.Elements.Add(newElem);
                }
            }

            // Delete Element under cursor
            if (Raylib.IsMouseButtonPressed(MouseButton.Right))
            {
                _editingLevel.Elements.RemoveAll(e =>
                {
                    RayRect r = new RayRect(e.X, e.Y, e.Width > 0 ? e.Width : 16, e.Height > 0 ? e.Height : 16);
                    return Raylib.CheckCollisionPointRec(mouseWorldPos, r);
                });
            }

            // Save Level (Ctrl + S)
            if (Raylib.IsKeyDown(KeyboardKey.LeftControl) && Raylib.IsKeyPressed(KeyboardKey.S))
            {
                _editingLevel.SaveToFile(_activeCustomPath);
                SetEditorStatus("Level Saved Successfully!");
            }

            // Playtest from editor (T / F5)
            if (Raylib.IsKeyPressed(KeyboardKey.T) || Raylib.IsKeyPressed(KeyboardKey.F5))
            {
                _editingLevel.SaveToFile(_activeCustomPath);
                StartCustomLevel(_activeCustomPath);
            }

            if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                _customLevelFiles = CustomLevelManager.GetLevelFiles();
                _state = GameState.CustomBrowser;
            }
        }

        private void SetEditorStatus(string msg)
        {
            _editorStatusMsg = msg;
            _editorStatusTimer = 2.5f;
        }

        private void UpdatePlaying(float dt)
        {
            _activeScene?.Update(dt);
            SoundManager.UpdateMusic();

            if (Raylib.IsKeyPressed(KeyboardKey.R))
            {
                if (_isCustomLevelActive) StartCustomLevel(_activeCustomPath, _player?.Score ?? 0, _player?.Lives ?? 3);
                else StartStandardLevel(_currentLevel, _player?.Score ?? 0, _player?.Lives ?? 3);
            }

            if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                SoundManager.StopMusic();
                _state = _isCustomLevelActive ? GameState.CustomBrowser : GameState.MainMenu;
            }

            if (_player != null)
            {
                if (_player.LevelCompleted)
                {
                    _state = GameState.LevelComplete;
                }
                else if (_player.Lives <= 0)
                {
                    _state = GameState.GameOver;
                }
            }
        }

        private void UpdateLevelComplete()
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space))
            {
                if (_isCustomLevelActive)
                {
                    _state = GameState.CustomBrowser;
                }
                else if (_currentLevel < LevelBuilder.TotalLevels)
                {
                    StartStandardLevel(_currentLevel + 1, _player?.Score ?? 0, _player?.Lives ?? 3);
                }
                else
                {
                    _state = GameState.GameWon;
                }
            }
        }

        private void UpdateGameOver()
        {
            SoundManager.StopMusic();
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.R))
            {
                if (_isCustomLevelActive) StartCustomLevel(_activeCustomPath, 0, 3);
                else StartStandardLevel(_currentLevel, 0, 3);
            }
            if (Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                _state = _isCustomLevelActive ? GameState.CustomBrowser : GameState.MainMenu;
            }
        }

        private void UpdateGameWon()
        {
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Space) || Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                _state = GameState.MainMenu;
            }
        }

        #endregion

        #region Draw Dispatcher

        private void Draw()
        {
            switch (_state)
            {
                case GameState.MainMenu:
                    DrawMainMenuScreen();
                    break;

                case GameState.LevelSelect:
                    DrawLevelSelectScreen();
                    break;

                case GameState.CustomBrowser:
                    DrawCustomBrowserScreen();
                    break;

                case GameState.LevelEditor:
                    DrawLevelEditorScreen();
                    break;

                case GameState.Playing:
                    _activeScene?.Draw();
                    DrawHUD();
                    break;

                case GameState.LevelComplete:
                    _activeScene?.Draw();
                    DrawHUD();
                    DrawLevelCompleteScreen();
                    break;

                case GameState.GameOver:
                    _activeScene?.Draw();
                    DrawHUD();
                    DrawGameOverScreen();
                    break;

                case GameState.GameWon:
                    DrawGameWonScreen();
                    break;
            }
        }

        #endregion

        #region Screen Views & HUD

        private void DrawMainMenuScreen()
        {
            float bob = MathF.Sin(Time.TotalTime * 3f) * 3f;

            Raylib.DrawText(EngineInfo.Title, 55, 30 + (int)bob, 22, new RayColor(70, 200, 255, 255));
            Raylib.DrawText(EngineInfo.Title, 54, 29 + (int)bob, 22, new RayColor(255, 255, 255, 255));

            Raylib.DrawText("A 2D Retro Precision Platformer", 70, 56, 10, new RayColor(140, 160, 190, 255));

            string[] menuItems = { "PLAY CAMPAIGN", "LEVEL SELECT", "CUSTOM LEVEL BROWSER" };
            for (int i = 0; i < menuItems.Length; i++)
            {
                bool sel = (_menuSelection == i);
                string text = sel ? $"> {menuItems[i]} <" : $"  {menuItems[i]}  ";
                RayColor col = sel ? new RayColor(255, 225, 80, 255) : new RayColor(170, 180, 200, 255);
                Raylib.DrawText(text, 65, 85 + (i * 20), 11, col);
            }

            Raylib.DrawText("[W/S/Arrows] Select   [Space/Enter] Confirm", 45, 155, 9, new RayColor(90, 105, 130, 255));
        }

        private void DrawLevelSelectScreen()
        {
            Raylib.DrawText("CAMPAIGN STAGES (35)", 85, 12, 14, new RayColor(255, 225, 80, 255));

            // Compact 7-column grid so all 35 levels fit
            const int cols = 7;
            const int boxW = 36;
            const int boxH = 22;
            const int startX = 18;
            const int startY = 32;
            const int gapX = 4;
            const int gapY = 4;

            for (int i = 1; i <= LevelBuilder.TotalLevels; i++)
            {
                int col = (i - 1) % cols;
                int row = (i - 1) / cols;
                int x = startX + col * (boxW + gapX);
                int y = startY + row * (boxH + gapY);

                bool isSelected = (_levelSelectIndex == i);

                RayColor boxCol = isSelected ? new RayColor(60, 150, 240, 255) : new RayColor(35, 45, 65, 255);
                Raylib.DrawRectangle(x, y, boxW, boxH, boxCol);
                Raylib.DrawRectangleLines(x, y, boxW, boxH, isSelected ? RayColor.White : new RayColor(65, 80, 110, 255));

                string num = i.ToString();
                int textOffset = i >= 10 ? 8 : 12;
                Raylib.DrawText(num, x + textOffset, y + 6, 10, isSelected ? RayColor.White : new RayColor(180, 190, 210, 255));
            }

            Raylib.DrawText("[A/D/W/S] Browse  [Enter] Launch  [Esc] Back", 45, 165, 9, new RayColor(130, 145, 170, 255));
        }

        private void DrawCustomBrowserScreen()
        {
            Raylib.DrawText("COMMUNITY LEVEL BROWSER", 60, 12, 14, new RayColor(255, 225, 80, 255));
            Raylib.DrawText("Play, create & learn game design!", 80, 28, 9, new RayColor(140, 160, 180, 255));

            // Level List Frame
            Raylib.DrawRectangle(25, 42, 270, 95, new RayColor(20, 24, 36, 255));
            Raylib.DrawRectangleLines(25, 42, 270, 95, new RayColor(50, 65, 90, 255));

            if (_customLevelFiles.Count == 0)
            {
                Raylib.DrawText("No Custom Levels Found! Press [N] to Create One.", 35, 80, 9, new RayColor(200, 100, 100, 255));
            }
            else
            {
                int start = Math.Max(0, _browserSelectedIndex - 3);
                int count = Math.Min(4, _customLevelFiles.Count - start);

                for (int i = 0; i < count; i++)
                {
                    int index = start + i;
                    bool isSel = (index == _browserSelectedIndex);
                    string fileName = Path.GetFileNameWithoutExtension(_customLevelFiles[index]);

                    if (isSel)
                    {
                        Raylib.DrawRectangle(28, 46 + (i * 22), 264, 20, new RayColor(45, 75, 115, 255));
                    }

                    string prefix = isSel ? "> " : "  ";
                    Raylib.DrawText($"{prefix}{fileName}", 32, 51 + (i * 22), 10, isSel ? RayColor.White : new RayColor(170, 185, 200, 255));
                }
            }

            // Bottom Controls Bar
            Raylib.DrawText("[Enter] Play  [E] Edit  [N] New Level  [Esc] Back", 28, 145, 9, new RayColor(100, 220, 255, 255));
            Raylib.DrawText("Levels stored in /Levels as editable JSON files!", 40, 162, 8, new RayColor(120, 130, 150, 255));
        }

        private void DrawLevelEditorScreen()
        {
            // Background Grid Lines
            int gridStep = 8;
            for (int x = -(int)_editorCameraPos.X % gridStep; x < VirtualWidth; x += gridStep)
                Raylib.DrawLine(x, 22, x, VirtualHeight, new RayColor(25, 30, 45, 255));
            for (int y = -(int)_editorCameraPos.Y % gridStep; y < VirtualHeight; y += gridStep)
            {
                if (y >= 22) Raylib.DrawLine(0, y, VirtualWidth, y, new RayColor(25, 30, 45, 255));
            }

            // Draw Spawn Marker
            Vector2 spawnScreen = new Vector2(_editingLevel.SpawnX - _editorCameraPos.X, _editingLevel.SpawnY - _editorCameraPos.Y);
            Raylib.DrawRectangleLines((int)spawnScreen.X, (int)spawnScreen.Y, 10, 15, new RayColor(70, 255, 100, 255));
            Raylib.DrawText("P", (int)spawnScreen.X + 2, (int)spawnScreen.Y + 2, 10, new RayColor(70, 255, 100, 255));

            // Draw Editor Elements
            foreach (var elem in _editingLevel.Elements)
            {
                Vector2 sPos = new Vector2(elem.X - _editorCameraPos.X, elem.Y - _editorCameraPos.Y);

                switch (elem.Type)
                {
                    case ElementType.SolidBlock:
                        Raylib.DrawRectangle((int)sPos.X, (int)sPos.Y, elem.Width, elem.Height, new RayColor(70, 85, 110, 255));
                        Raylib.DrawRectangleLines((int)sPos.X, (int)sPos.Y, elem.Width, elem.Height, new RayColor(120, 140, 170, 255));
                        break;

                    case ElementType.Platform:
                        Raylib.DrawRectangle((int)sPos.X, (int)sPos.Y, elem.Width, elem.Height, new RayColor(90, 130, 160, 255));
                        break;

                    case ElementType.Spike:
                        Raylib.DrawRectangle((int)sPos.X, (int)sPos.Y, elem.Width, 8, new RayColor(230, 60, 60, 255));
                        break;

                    case ElementType.Spring:
                        Raylib.DrawRectangle((int)sPos.X, (int)sPos.Y, 16, 6, new RayColor(255, 180, 40, 255));
                        break;

                    case ElementType.Gem:
                        Raylib.DrawRectangle((int)sPos.X + 2, (int)sPos.Y + 2, 4, 4, new RayColor(255, 230, 80, 255));
                        break;

                    case ElementType.Slime:
                        Raylib.DrawRectangle((int)sPos.X, (int)sPos.Y, 12, 10, new RayColor(230, 80, 130, 255));
                        break;

                    case ElementType.Flag:
                        Raylib.DrawRectangle((int)sPos.X, (int)sPos.Y, 14, 28, new RayColor(60, 220, 120, 255));
                        break;
                }
            }

            // Draw Snapping Cursor
            Vector2 mouseWindowPos = Raylib.GetMousePosition();
            Vector2 mouseVirtualPos = _canvas!.WindowToVirtual(mouseWindowPos, Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
            Vector2 mouseWorldPos = mouseVirtualPos + _editorCameraPos;
            float snapX = MathF.Floor(mouseWorldPos.X / 8f) * 8f - _editorCameraPos.X;
            float snapY = MathF.Floor(mouseWorldPos.Y / 8f) * 8f - _editorCameraPos.Y;

            Raylib.DrawRectangleLines((int)snapX, (int)snapY, 16, 16, new RayColor(255, 255, 255, 150));

            // Top Editor Ribbon HUD
            Raylib.DrawRectangle(0, 0, VirtualWidth, 20, new RayColor(10, 14, 22, 240));
            Raylib.DrawText($"TOOL: {_editorSelectedTool} (1-8)", 4, 6, 9, new RayColor(255, 220, 80, 255));
            Raylib.DrawText("[L-Click] Place  [R-Click] Del  [T] Test  [Ctrl+S] Save", 95, 6, 8, new RayColor(180, 200, 220, 255));

            // Status message toast
            if (_editorStatusTimer > 0)
            {
                Raylib.DrawRectangle(60, VirtualHeight - 20, 200, 16, new RayColor(0, 0, 0, 200));
                Raylib.DrawText(_editorStatusMsg, 68, VirtualHeight - 16, 9, new RayColor(100, 255, 150, 255));
            }
        }

        private void DrawHUD()
        {
            if (_player == null) return;

            Raylib.DrawRectangle(4, 4, 75, 15, new RayColor(0, 0, 0, 150));
            Raylib.DrawText($"SCORE: {_player.Score}", 8, 8, 9, new RayColor(255, 230, 80, 255));

            Raylib.DrawRectangle(82, 4, 55, 15, new RayColor(0, 0, 0, 150));
            Raylib.DrawText($"LIVES: {_player.Lives}", 86, 8, 9, new RayColor(255, 90, 90, 255));

            Raylib.DrawRectangle(VirtualWidth - 75, 4, 71, 15, new RayColor(0, 0, 0, 150));
            string lvlLabel = _isCustomLevelActive ? "CUSTOM" : $"LVL: {_currentLevel}/{LevelBuilder.TotalLevels}";
            Raylib.DrawText(lvlLabel, VirtualWidth - 71, 8, 9, new RayColor(140, 220, 255, 255));
        }

        private void DrawLevelCompleteScreen()
        {
            Raylib.DrawRectangle(50, 45, 220, 90, new RayColor(10, 14, 24, 230));
            Raylib.DrawRectangleLines(50, 45, 220, 90, new RayColor(70, 210, 140, 255));

            Raylib.DrawText("STAGE CLEARED!", 90, 58, 16, new RayColor(80, 255, 150, 255));
            string desc = _isCustomLevelActive ? "Custom Level Conquered!" : $"Level {_currentLevel} Complete!";
            Raylib.DrawText(desc, 92, 80, 10, RayColor.White);
            Raylib.DrawText("Press [Enter] to Continue", 92, 108, 10, new RayColor(255, 230, 90, 255));
        }

        private void DrawGameOverScreen()
        {
            Raylib.DrawRectangle(50, 45, 220, 90, new RayColor(10, 14, 24, 230));
            Raylib.DrawRectangleLines(50, 45, 220, 90, new RayColor(240, 60, 60, 255));

            Raylib.DrawText("GAME OVER", 110, 58, 16, new RayColor(255, 70, 70, 255));
            Raylib.DrawText("Out of Lives!", 128, 80, 10, RayColor.White);
            Raylib.DrawText("Press [R] Retry  |  [Esc] Menu", 80, 108, 10, new RayColor(200, 200, 200, 255));
        }

        private void DrawGameWonScreen()
        {
            Raylib.DrawRectangle(40, 35, 240, 110, new RayColor(10, 14, 24, 240));
            Raylib.DrawRectangleLines(40, 35, 240, 110, new RayColor(255, 215, 0, 255));

            Raylib.DrawText("CONGRATULATIONS!", 75, 48, 16, new RayColor(255, 220, 60, 255));
            Raylib.DrawText($"You conquered all {LevelBuilder.TotalLevels} Levels!", 70, 72, 10, RayColor.White);
            Raylib.DrawText($"Final Score: {_player?.Score}", 115, 92, 11, new RayColor(90, 230, 255, 255));
            Raylib.DrawText("Press [Enter] or [Esc] for Menu", 72, 118, 10, new RayColor(180, 190, 200, 255));
        }

        private void DrawDebugHUD()
        {
            int fps = Raylib.GetFPS();
            string debugText = $"FPS: {fps} | Scene: {_activeScene?.Name} | State: {_state}";
            Raylib.DrawText(debugText, 4, VirtualHeight - 12, 8, new RayColor(180, 255, 120, 220));
        }

        #endregion
    }

    #endregion

    public static class Program
    {
        public static void Main()
        {
            Console.WriteLine($"[PixelEngine] Initializing {EngineInfo.Title} v{EngineInfo.Version}...");
            var app = new PixelApp();
            app.Run();
        }
    }
}