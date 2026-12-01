using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace PenaltyShooter;

public enum CupRound { QuarterFinal, SemiFinal, Final, Champion, Eliminated }
public enum PlayState { Aim, BallFlight, RoundResult, TournamentResult }

public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _batch = null!;
    private Texture2D _pixel = null!;
    private KeyboardState _previous;
    private readonly Random _random = new();

    private readonly Color grass = new(39, 112, 69);
    private readonly Color brightGrass = new(45, 124, 74);
    private readonly Color gold = new(250, 198, 71);
    private readonly Color ink = new(16, 29, 39);
    private readonly Vector2 goal = new(410, 184);
    private const float GoalWidth = 460;
    private const float GoalHeight = 218;
    private readonly Vector2 ballStart = new(640, 641);

    private CupRound cupRound = CupRound.QuarterFinal;
    private PlayState state = PlayState.Aim;
    private int playerGoals;
    private int cpuGoals;
    private int playerShots;
    private bool lastShotScored;
    private bool[] playerShotResults = new bool[5];
    private bool[] cpuShotResults = new bool[5];
    private float aimX;
    private float power = .75f;
    private Vector2 ballPosition;
    private Vector2 ballVelocity;
    private Vector2 keeperPosition;
    private float keeperDirection;
    private float ballFlight;
    private float keeperTargetX;
    private float keeperReaction;
    private float celebrationTime;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 800,
            SynchronizeWithVerticalRetrace = true
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "COPA DE PENALES";
    }

    protected override void Initialize()
    {
        _graphics.ApplyChanges();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        ResetRound();
    }

    private string RoundName => cupRound switch
    {
        CupRound.QuarterFinal => "CUARTOS DE FINAL",
        CupRound.SemiFinal => "SEMIFINAL",
        CupRound.Final => "GRAN FINAL",
        CupRound.Champion => "CAMPEON",
        _ => "ELIMINADO"
    };

    private void ResetRound()
    {
        playerGoals = cpuGoals = playerShots = 0;
        playerShotResults = new bool[5];
        cpuShotResults = new bool[5];
        ballPosition = ballStart;
        aimX = 0;
        power = .75f;
        keeperPosition = new Vector2(640, 361);
        keeperDirection = _random.Next(2) == 0 ? -1 : 1;
        state = PlayState.Aim;
    }

    protected override void Update(GameTime gameTime)
    {
        KeyboardState keys = Keyboard.GetState();
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (keys.IsKeyDown(Keys.Escape)) Exit();

        switch (state)
        {
            case PlayState.Aim:
                if (keys.IsKeyDown(Keys.Left) || keys.IsKeyDown(Keys.A)) aimX -= 260 * dt;
                if (keys.IsKeyDown(Keys.Right) || keys.IsKeyDown(Keys.D)) aimX += 260 * dt;
                if (keys.IsKeyDown(Keys.Up) || keys.IsKeyDown(Keys.W)) power += .55f * dt;
                if (keys.IsKeyDown(Keys.Down) || keys.IsKeyDown(Keys.S)) power -= .55f * dt;
                aimX = MathHelper.Clamp(aimX, -GoalWidth * .42f, GoalWidth * .42f);
                power = MathHelper.Clamp(power, .35f, 1f);
                keeperPosition.X += keeperDirection * 115f * dt;
                if (keeperPosition.X < goal.X + 55 || keeperPosition.X > goal.X + GoalWidth - 55) keeperDirection *= -1;
                if (Pressed(keys, Keys.Space)) Shoot();
                break;
            case PlayState.BallFlight:
                UpdateShot(dt);
                break;
            case PlayState.RoundResult:
                celebrationTime += dt;
                if (Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Space)) AdvanceAfterRound();
                break;
            case PlayState.TournamentResult:
                if (Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Space))
                {
                    cupRound = CupRound.QuarterFinal;
                    ResetRound();
                }
                break;
        }

        _previous = keys;
        base.Update(gameTime);
    }

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _previous.IsKeyUp(key);

    private void Shoot()
    {
        float ratio = (ballStart.X + aimX - goal.X) / GoalWidth;
        keeperTargetX = goal.X + MathHelper.Clamp(ratio, .06f, .94f) * GoalWidth;
        keeperReaction = 0;
        ballFlight = 0;
        ballPosition = ballStart;
        Vector2 direction = new(aimX, -GoalHeight * 1.75f);
        direction.Normalize();
        ballVelocity = direction * (680 + 360 * power);
        playerShots++;
        state = PlayState.BallFlight;
    }

    private void UpdateShot(float dt)
    {
        ballFlight += dt;
        keeperReaction += dt;
        keeperPosition.X = MathHelper.Lerp(keeperPosition.X, keeperTargetX, MathHelper.Clamp(dt * (keeperReaction < .13f ? 1f : 5.2f), 0, 1));
        ballPosition += ballVelocity * dt;

        float perspective = MathHelper.Clamp((ballStart.Y - ballPosition.Y) / (ballStart.Y - goal.Y), 0, 1);
        float apparentRadius = MathHelper.Lerp(19, 9, perspective);
        bool atGoal = ballPosition.Y <= goal.Y + GoalHeight + 13;
        if (atGoal || ballFlight > 1.2f)
        {
            bool inside = ballPosition.X >= goal.X + 12 && ballPosition.X <= goal.X + GoalWidth - 12 && ballPosition.Y >= goal.Y + 8;
            float keeperReach = MathHelper.Lerp(53, 34, perspective);
            bool saved = inside && Math.Abs(ballPosition.X - keeperPosition.X) < keeperReach && ballPosition.Y > goal.Y + GoalHeight * .42f;
            bool scored = inside && !saved;
            _ = apparentRadius;
            FinishShot(scored);
        }
    }

    private void FinishShot(bool scored)
    {
        lastShotScored = scored;
        playerShotResults[playerShots - 1] = scored;
        if (scored) playerGoals++;

        // El rival remata su tanda. La probabilidad sube gradualmente en cada fase.
        int cpuShot = playerShots - 1;
        float chance = cupRound switch { CupRound.QuarterFinal => .48f, CupRound.SemiFinal => .58f, _ => .66f };
        bool cpuScored = _random.NextDouble() < chance;
        cpuShotResults[cpuShot] = cpuScored;
        if (cpuScored) cpuGoals++;

        ballPosition = ballStart;
        state = playerShots >= 5 ? PlayState.RoundResult : PlayState.Aim;
    }

    private void AdvanceAfterRound()
    {
        if (playerGoals <= cpuGoals)
        {
            cupRound = CupRound.Eliminated;
            state = PlayState.TournamentResult;
            return;
        }

        cupRound = cupRound switch
        {
            CupRound.QuarterFinal => CupRound.SemiFinal,
            CupRound.SemiFinal => CupRound.Final,
            CupRound.Final => CupRound.Champion,
            _ => CupRound.Champion
        };
        if (cupRound == CupRound.Champion) state = PlayState.TournamentResult;
        else ResetRound();
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(11, 24, 34));
        _batch.Begin(samplerState: SamplerState.PointClamp);
        DrawStadium();
        DrawField();
        DrawGoal();
        DrawKeeper();
        DrawBall();
        DrawTopHud();
        DrawAimHud();
        if (state == PlayState.RoundResult) DrawRoundResult();
        if (state == PlayState.TournamentResult) DrawTournamentResult();
        _batch.End();
        base.Draw(gameTime);
    }

    private void DrawStadium()
    {
        Rect(0, 0, 1280, 200, new Color(20, 32, 45));
        Rect(0, 0, 1280, 10, new Color(32, 49, 63));
        // Tribunas, luces y público estilizado.
        for (int row = 0; row < 4; row++)
        {
            int y = 31 + row * 31;
            Rect(38 + row * 12, y, 1204 - row * 24, 2, new Color(65, 78, 89));
            for (int i = 0; i < 80; i++)
            {
                int x = 48 + i * 15 + (row % 2) * 7;
                int seed = (i * 13 + row * 7) % 5;
                Color crowd = seed switch { 0 => new Color(230, 82, 72), 1 => new Color(237, 193, 81), 2 => new Color(224, 229, 222), 3 => new Color(70, 141, 195), _ => new Color(102, 188, 130) };
                Disc(x, y - 5, 2, crowd);
            }
        }
        for (int x = 135; x <= 1145; x += 1010)
        {
            Rect(x, 15, 8, 118, new Color(105, 121, 130));
            for (int i = 0; i < 4; i++) Rect(x - 21 + i * 13, 9, 10, 12, new Color(255, 242, 188));
        }
    }

    private void DrawField()
    {
        Rect(0, 190, 1280, 610, grass);
        for (int i = 0; i < 10; i++)
            Rect(i * 128, 190, 64, 610, new Color(255, 255, 255, 10));
        // Área, punto penal y perspectiva del césped.
        Rect(0, 420, 1280, 2, new Color(225, 238, 224, 120));
        Rect(330, 399, 620, 3, new Color(235, 241, 230, 210));
        Rect(410, 402, 460, 3, new Color(235, 241, 230, 210));
        Rect(330, 402, 3, 112, new Color(235, 241, 230, 210));
        Rect(947, 402, 3, 112, new Color(235, 241, 230, 210));
        Disc(640, 641, 5, Color.White);
        // Sombra debajo del arco y la pelota.
        Ellipse(640, 405, 244, 18, new Color(15, 44, 30, 95));
    }

    private void DrawGoal()
    {
        Rect(400, 174, 480, 238, new Color(18, 30, 38, 90));
        Rect((int)goal.X, (int)goal.Y, (int)GoalWidth, (int)GoalHeight, new Color(220, 233, 229));
        Rect((int)goal.X + 8, (int)goal.Y + 8, (int)GoalWidth - 16, (int)GoalHeight - 8, new Color(34, 79, 73));
        Rect((int)goal.X + 8, (int)goal.Y + 8, (int)GoalWidth - 16, (int)GoalHeight - 8, new Color(214, 225, 220, 220));
        for (int x = 420; x < 874; x += 23) Rect(x, 192, 1, 205, new Color(125, 143, 140, 180));
        for (int y = 200; y < 406; y += 22) Rect(418, y, 444, 1, new Color(125, 143, 140, 180));
        // Postes con sombra sutil y brillo.
        Rect(398, 176, 12, 239, new Color(177, 187, 184));
        Rect(398, 174, 12, 239, Color.White);
        Rect(870, 174, 12, 239, Color.White);
        Rect(398, 174, 484, 13, new Color(243, 246, 239));
        Rect(405, 178, 468, 3, Color.White);
    }

    private void DrawKeeper()
    {
        float x = keeperPosition.X;
        float y = keeperPosition.Y;
        Ellipse(x, y + 34, 39, 9, new Color(15, 35, 27, 105));
        // Brazos extendidos, torso, guantes y rostro.
        Rect((int)x - 57, (int)y - 2, 114, 13, new Color(31, 78, 191));
        Disc((int)x - 59, (int)y + 3, 11, new Color(247, 185, 133));
        Disc((int)x + 59, (int)y + 3, 11, new Color(247, 185, 133));
        Rect((int)x - 24, (int)y - 12, 48, 57, new Color(23, 57, 153));
        Rect((int)x - 24, (int)y + 22, 48, 7, new Color(250, 198, 71));
        Disc((int)x, (int)y - 24, 18, new Color(247, 194, 149));
        Rect((int)x - 16, (int)y - 43, 32, 9, new Color(28, 37, 45));
        Rect((int)x - 16, (int)y - 26, 5, 3, ink);
        Rect((int)x + 9, (int)y - 26, 5, 3, ink);
        Rect((int)x - 22, (int)y + 43, 18, 24, new Color(35, 39, 48));
        Rect((int)x + 4, (int)y + 43, 18, 24, new Color(35, 39, 48));
    }

    private void DrawBall()
    {
        if (state == PlayState.Aim)
        {
            float indicatorX = ballStart.X + aimX;
            Rect((int)indicatorX - 2, 561, 4, 56, new Color(250, 198, 71, 145));
            Disc((int)indicatorX, 556, 5, gold);
        }
        float travel = MathHelper.Clamp((ballStart.Y - ballPosition.Y) / 370f, 0, 1);
        float radius = MathHelper.Lerp(18, 8, travel);
        Ellipse(ballPosition.X, ballPosition.Y + radius + 3, radius * 1.5f, radius * .42f, new Color(10, 24, 14, 110));
        Disc((int)ballPosition.X, (int)ballPosition.Y, (int)radius + 2, new Color(41, 47, 45));
        Disc((int)ballPosition.X, (int)ballPosition.Y, (int)radius, new Color(244, 245, 232));
        Disc((int)ballPosition.X - (int)(radius * .25f), (int)ballPosition.Y - (int)(radius * .2f), Math.Max(2, (int)(radius * .22f)), new Color(32, 39, 41));
        if (state == PlayState.Aim)
        {
            Rect(44, 728, 175, 8, new Color(218, 223, 215));
            Rect(44, 728, (int)(175 * power), 8, gold);
            Text("POTENCIA", 44, 744, 1, new Color(222, 231, 220));
        }
    }

    private void DrawTopHud()
    {
        Rect(26, 18, 1228, 105, new Color(10, 20, 29, 238));
        Rect(26, 18, 6, 105, gold);
        Text("COPA DE PENALES", 54, 31, 2, Color.White);
        Text(RoundName, 54, 69, 1, new Color(178, 193, 198));
        Text("TU EQUIPO", 477, 33, 1, new Color(174, 192, 196));
        Text("VS", 624, 42, 1, gold);
        Text("RIVAL", 700, 33, 1, new Color(174, 192, 196));
        Text(playerGoals.ToString(), 526, 57, 3, Color.White);
        Text(cpuGoals.ToString(), 758, 57, 3, Color.White);
        for (int i = 0; i < 5; i++)
        {
            Disc(552 + i * 21, 100, 6, i < playerShots ? (playerShotResults[i] ? new Color(91, 220, 139) : new Color(238, 99, 90)) : new Color(94, 111, 121));
            Disc(740 + i * 21, 100, 6, i < playerShots ? (cpuShotResults[i] ? new Color(91, 220, 139) : new Color(238, 99, 90)) : new Color(94, 111, 121));
        }
        Text("FASE", 1030, 35, 1, new Color(174, 192, 196));
        Text(cupRound switch { CupRound.QuarterFinal => "01 / 03", CupRound.SemiFinal => "02 / 03", CupRound.Final => "03 / 03", _ => "COPA" }, 1030, 62, 1, gold);
    }

    private void DrawAimHud()
    {
        if (state != PlayState.Aim) return;
        Rect(430, 680, 420, 68, new Color(10, 20, 29, 205));
        Text("A  D  DIRECCION", 454, 696, 1, Color.White);
        Text("W  S  POTENCIA", 454, 720, 1, Color.White);
        Rect(710, 705, 2, 26, new Color(255, 255, 255, 70));
        Text("ESPACIO  TIRAR", 733, 709, 1, gold);
    }

    private void DrawRoundResult()
    {
        Rect(0, 0, 1280, 800, new Color(5, 12, 18, 170));
        Rect(340, 262, 600, 276, new Color(16, 29, 39));
        Rect(340, 262, 600, 5, gold);
        bool won = playerGoals > cpuGoals;
        Text(won ? "FASE SUPERADA" : "FIN DE LA COPA", won ? 451 : 462, 298, 2, won ? new Color(103, 226, 151) : new Color(250, 133, 119));
        Text("TU EQUIPO", 444, 366, 1, new Color(172, 190, 197));
        Text($"{playerGoals}  -  {cpuGoals}", 536, 388, 2, Color.White);
        Text("RIVAL", 748, 366, 1, new Color(172, 190, 197));
        Text(won ? (cupRound == CupRound.Final ? "CAMPEON!" : "SIGUIENTE FASE") : "ELIMINADO", won ? 506 : 552, 448, 1, gold);
        Text("ENTER  CONTINUAR", 506, 493, 1, new Color(205, 215, 210));
    }

    private void DrawTournamentResult()
    {
        Rect(0, 0, 1280, 800, new Color(5, 12, 18, 195));
        Rect(260, 205, 760, 390, new Color(16, 29, 39));
        Rect(260, 205, 760, 6, gold);
        bool won = cupRound == CupRound.Champion;
        Text(won ? "CAMPEONES DE LA COPA" : "FIN DEL TORNEO", won ? 400 : 471, 250, 2, won ? gold : new Color(233, 113, 103));
        if (won)
        {
            // Premio solicitado, mostrado exactamente como lo escribiste.
            Text("9/12/18", 498, 345, 4, Color.White);
            Text("FELICIDADES, CAMPEON", 457, 424, 1, new Color(172, 221, 183));
        }
        else
        {
            Text("LUNA 6767", 455, 350, 3, new Color(250, 198, 71));
            Text("VUELVE A INTENTARLO", 465, 425, 1, new Color(211, 220, 215));
        }
        Text("ENTER  NUEVA COPA", 479, 520, 1, new Color(205, 215, 210));
    }

    private void Rect(int x, int y, int width, int height, Color color)
    {
        if (width > 0 && height > 0) _batch.Draw(_pixel, new Rectangle(x, y, width, height), color);
    }

    private void Disc(int x, int y, int radius, Color color)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            int half = (int)Math.Sqrt(Math.Max(0, radius * radius - dy * dy));
            Rect(x - half, y + dy, half * 2 + 1, 1, color);
        }
    }

    private void Ellipse(float cx, float cy, float rx, float ry, Color color)
    {
        if (rx <= 0 || ry <= 0) return;
        int yRadius = (int)ry;
        for (int dy = -yRadius; dy <= yRadius; dy++)
        {
            float normalized = dy / ry;
            int half = (int)(rx * Math.Sqrt(Math.Max(0, 1 - normalized * normalized)));
            Rect((int)cx - half, (int)cy + dy, half * 2 + 1, 1, color);
        }
    }

    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
        ['B'] = new[] { "11110", "10001", "10001", "11110", "10001", "10001", "11110" },
        ['C'] = new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" },
        ['D'] = new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" },
        ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
        ['F'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "10000" },
        ['G'] = new[] { "01111", "10000", "10000", "10111", "10001", "10001", "01111" },
        ['H'] = new[] { "10001", "10001", "10001", "11111", "10001", "10001", "10001" },
        ['I'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" },
        ['J'] = new[] { "00111", "00010", "00010", "00010", "10010", "10010", "01100" },
        ['K'] = new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" },
        ['L'] = new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" },
        ['M'] = new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" },
        ['N'] = new[] { "10001", "11001", "11001", "10101", "10011", "10011", "10001" },
        ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
        ['P'] = new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" },
        ['Q'] = new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" },
        ['R'] = new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" },
        ['S'] = new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" },
        ['T'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" },
        ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
        ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
        ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" },
        ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" },
        ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
        ['Z'] = new[] { "11111", "00001", "00010", "00100", "01000", "10000", "11111" },
        ['0'] = new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
        ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
        ['2'] = new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" },
        ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
        ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
        ['5'] = new[] { "11111", "10000", "10000", "11110", "00001", "00001", "11110" },
        ['6'] = new[] { "01110", "10000", "10000", "11110", "10001", "10001", "01110" },
        ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
        ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
        ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00001", "01110" },
        ['/'] = new[] { "00001", "00010", "00010", "00100", "01000", "01000", "10000" },
        ['-'] = new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" },
        ['!'] = new[] { "00100", "00100", "00100", "00100", "00100", "00000", "00100" }
    };

    private void Text(string text, int x, int y, int scale, Color color)
    {
        int cursor = x;
        foreach (char raw in text)
        {
            char ch = char.ToUpperInvariant(raw);
            if (ch == ' ') { cursor += 6 * scale; continue; }
            if (Glyphs.TryGetValue(ch, out string[]? glyph))
            {
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if (glyph[row][col] == '1') Rect(cursor + col * scale, y + row * scale, scale, scale, color);
            }
            cursor += 6 * scale;
        }
    }
}
