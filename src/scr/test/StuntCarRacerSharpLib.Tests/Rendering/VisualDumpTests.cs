// 'Stunt Car Racer - The Sharp Kind' - Andy Hawkins 2026.
// 'Stunt Car Racer Remake' - sourceforge.net/projects/stuntcarremake.
// Stunt Car Racer (C) Geoff Crammond / MicroStyle / MicroProse 1989.

using SharpKind;
using SharpKind.Assets;
using SharpKind.Graphics;
using StuntCarRacerSharpLib.Cars;
using StuntCarRacerSharpLib.Rendering;
using StuntCarRacerSharpLib.Tracks;
using Xunit;

namespace StuntCarRacerSharpLib.Tests.Rendering;

// Renders frames through the real software rasterizer and saves BMP files
// for visual inspection (found under StuntCarRacerFrames in the temp dir).
public class VisualDumpTests
{
    [Fact]
    public void DumpFrames()
    {
        using Scene scene = new(Path.Combine(Path.GetTempPath(), "StuntCarRacerFrames"));

        DumpDrivingFrames(scene);
        scene.SaveHudFrame("frame_hud.bmp");

        // The track-preview viewpoint: the camera angle that exposed the floating-track bug.
        scene.SavePreviewFrame("frame_preview.bmp");

        // the track menu's authentic menu.png overlay (transparent centre
        // panel over the orbiting world view)
        scene.SaveMenuFrame("frame_menu.bmp");
    }

    private static void DumpDrivingFrames(Scene scene)
    {
        // frame at race start (car in the air above the start piece)
        scene.RenderAndSave("frame_start.bmp");

        // after dropping onto the road (the opponent should be just ahead)
        scene.Step(CarInput.None, 12);
        scene.RenderAndSave("frame_landed.bmp");

        // a moment later the opponent has pulled ahead into view
        scene.Step(CarInput.None, 10);
        scene.RenderAndSave("frame_opponent.bmp");

        // after accelerating down the straight
        scene.Step(CarInput.AccelBoost, 60);
        scene.RenderAndSave("frame_driving.bmp");

        // approaching / on the ramp
        scene.Step(CarInput.AccelBoost, 60);
        scene.RenderAndSave("frame_ramp.bmp");
    }

    private sealed class Scene : IDisposable
    {
        private readonly string _outDir;
        private readonly CarPhysics _car;
        private readonly OpponentPhysics _opponent;
        private readonly SoftwareGraphics _graphics;
        private readonly ScreenLayout _screen = new(640, 400);
        private readonly TrackRenderer _renderer;
        private readonly BackdropRenderer _backdrop;
        private readonly OpponentRenderer _opponentRenderer;
        private readonly SceneCamera _camera = new();
        private readonly List<WorldPolygon> _worldPolygons = [];
        private FastBitmap? _lastFrame;

        internal Scene(string outDir)
        {
            _outDir = outDir;
            Directory.CreateDirectory(outDir);

            Track track = Track.Load(TrackId.LittleRamp);
            _car = new(track);
            _car.StartRace();
            _opponent = new(track, _car, new RandomSource(new Random(3)));
            _opponent.StartRace();

            ScrPalette palette = new(AssetLocator.Create());
            _graphics = SoftwareGraphics.Create(640, 400, b => _lastFrame = b, AssetLocator.Create());
            _renderer = new(track, _graphics, _screen, palette, new(palette));
            _backdrop = new(_graphics, _screen, palette);
            _opponentRenderer = new(_opponent, new(palette), palette);
        }

        public void Dispose()
            => _graphics.Dispose();

        internal void Step(CarInput input, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                _car.Update(input);
                _opponent.Update();
            }
        }

        internal void RenderAndSave(string name)
        {
            _camera.FollowCar(_car);
            DrawWorld();
            Save(name);
        }

        // the driving frame with the in-game cockpit overlay: wheels,
        // engine, a part-grown damage crack, speed bar and read-outs
        internal void SaveHudFrame(string name)
        {
            HudRenderer hud = new(_graphics, _screen);
            _camera.FollowCar(_car);
            DrawWorld();
            hud.Draw(Cockpit());
            Save(name);
        }

        internal void SavePreviewFrame(string name)
        {
            const long centre = (long)Track.TrackCubes * Track.CubeSize / 2;
            _camera.LookAt(
                centre + ((_car.X - centre) / 2),
                _car.Y - ((long)Track.CubeSize / 2),
                centre + ((_car.Z - centre) / 2),
                _car.X,
                _car.Y,
                _car.Z);
            DrawWorld();
            Save(name);
        }

        internal void SaveMenuFrame(string name)
        {
            _graphics.Clear();
            _backdrop.Draw(_camera);
            _renderer.Draw(_camera);
            _graphics.DrawImagePart("Menu", new(0, 0), _screen.ScreenSize, new(0, 0), new(320, 200));
            Save(name);
        }

        private CockpitState Cockpit()
            => new(
                _car.LeftWheelFrame,
                _car.RightWheelFrame,
                _car.LeftWheelBounce,
                _car.RightWheelBounce,
                _car.BoostActivated != 0,
                120,
                0,
                _car.DisplaySpeed,
                2,
                15,
                -340,
                _car.OnChains,
                _car.WaitingToReleaseChains,
                _car.ZAngle,
                _car.CurrentLapTicks,
                _car.BestLapTicks);

        private void DrawWorld()
        {
            _graphics.Clear();
            _backdrop.Draw(_camera);
            _worldPolygons.Clear();
            _opponentRenderer.AppendWorldPolygons(_worldPolygons);
            _renderer.Draw(_camera, _worldPolygons, _car.CurrentPiece, _car.CurrentSegment);
        }

        private void Save(string name)
        {
            _graphics.ScreenUpdate();
            Assert.NotNull(_lastFrame);
            BitmapWriter.Write(_lastFrame, Path.Combine(_outDir, name));
        }
    }
}
