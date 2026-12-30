using Godot;

// Continuous contours sampled in terrain coordinates, with no repeated necks.
public partial class ForegroundScenery : Node2D
{
	private const int SectionHeight = 384;
	private const int MaxWidth = 154; // About 20% less than the old 192px reach.
	private const int MinWidth = 24;
	private const float ScrollSpeed = 35f;
	[ExportGroup("Rock Edge")]
	[Export(PropertyHint.Range, "0,60,1")] public float Jaggedness { get; set; } = 24f;
	[Export(PropertyHint.Range, "8,128,1")] public int RockChunkSize { get; set; } = 48;
	[Export(PropertyHint.Range, "0,8,0.5")] public float FineRoughness { get; set; } = 0f;
	private readonly RandomNumberGenerator _random = new();
	private readonly FastNoiseLite[] _profiles = new FastNoiseLite[2];
	private readonly int[] _nextTop = new int[2];
	private float _scrollDistance;
	private Image _atlas;

	// When false the walls stop generating. Existing sections keep
	// scrolling and free themselves at the bottom, so the cave visibly
	// runs out rather than vanishing -- the scroll is the transition.
	public bool Generating { get; private set; } = false;

	public void SetGenerating(bool generating) => SetGenerating(generating, false);

	// fillImmediately builds enough sections to cover the screen at once
	// instead of waiting for them to scroll in. At 35 px/s a 720px screen
	// takes ~20s to fill, which is most of a stage -- far too late for a
	// level built around wall-mounted enemies. Called during the level
	// transition card, so the pop-in is hidden behind the fade.
	public void SetGenerating(bool generating, bool fillImmediately)
	{
		bool wasGenerating = Generating;
		Generating = generating;

		if (!generating || wasGenerating || !fillImmediately)
			return;

		for (int side = 0; side < 2; side++)
			FillScreen(side);
	}

	// Builds sections from the bottom of the screen upward, so the cave
	// is already established rather than creeping down from the top.
	private void FillScreen(int side)
	{
		float viewportHeight = GetViewportRect().Size.Y;

		_nextTop[side] = Mathf.CeilToInt(
			(viewportHeight - _scrollDistance) / SectionHeight) * SectionHeight;

		while (_nextTop[side] + _scrollDistance >= 0f)
			SpawnSection(side);
	}

	// Track sections without scanning children for every surface sample.
	private int _sectionCount;

	public bool HasWalls => _sectionCount > 0;

	public override void _Ready()
	{
		_random.Randomize();
		AddToGroup("foreground_scenery");
		_atlas = ResourceLoader.Load<Texture2D>("res://assets/24bit/Blocks.png").GetImage();
		_atlas.Convert(Image.Format.Rgba8);
		for (int y = 0; y < _atlas.GetHeight(); y++)
			for (int x = 0; x < _atlas.GetWidth(); x++)
			{
				Color pixel = _atlas.GetPixel(x, y);
				if (pixel.R > 0.5f && pixel.B > 0.5f && pixel.G < 0.1f)
					_atlas.SetPixel(x, y, Colors.Transparent);
			}
		for (int side = 0; side < 2; side++)
		{
			_profiles[side] = new FastNoiseLite
			{
				Seed = (int)_random.Randi(), Frequency = 0.0035f,
				NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth,
				FractalType = FastNoiseLite.FractalTypeEnum.None
			};
			_nextTop[side] = Mathf.CeilToInt(GetViewportRect().Size.Y / SectionHeight) * SectionHeight;

			while (_nextTop[side] >= 0)
			{
				if (Generating)
					SpawnSection(side);
				else
					_nextTop[side] -= SectionHeight;
			}
		}
	}

	public override void _ExitTree()
	{
		_atlas?.Dispose();
		foreach (FastNoiseLite profile in _profiles)
			profile?.Dispose();
	}

	private float SmoothWidthAt(int side, float y)
	{
		float broad = _profiles[side].GetNoise1D(y);
		float detail = _profiles[side].GetNoise1D(y * 2.3f + 1700f);
		return Mathf.Clamp(89f + broad * 72f + detail * 10f, MinWidth, MaxWidth);
	}

	private int WidthAt(int side, int y)
	{
		// Larger facets make recognizable rock chunks; fine noise is optional.
		int chunkSize = Mathf.Max(1, RockChunkSize);
		int ledgeY = Mathf.FloorToInt(y / (float)chunkSize) * chunkSize;
		float start = _profiles[side].GetNoise1D(ledgeY * 19f + 4300f);
		float end = _profiles[side].GetNoise1D((ledgeY + chunkSize) * 19f + 4300f);
		float chips = Mathf.Lerp(start, end, (y - ledgeY) / (float)chunkSize) * Mathf.Max(0f, Jaggedness)
			+ _profiles[side].GetNoise1D(y * 80f + 7200f) * Mathf.Max(0f, FineRoughness);
		return Mathf.Clamp(Mathf.RoundToInt(SmoothWidthAt(side, y) + chips), MinWidth, MaxWidth);
	}

	public float SmoothEdgeX(bool left, float globalY)
	{
		// The noise contour stays computable even with no walls on
		// screen, which would leave crawlers and turrets clinging to an
		// invisible surface in open space. Keyed on sections actually
		// present, not on Generating: when the cave stops generating the
		// last walls are still scrolling out, and anything mounted on
		// them must keep tracking the real rock until they are gone.
		if (_sectionCount <= 0)
			return left ? 0f : GetViewportRect().Size.X;

		float localY = ToLocal(new Vector2(GlobalPosition.X, globalY)).Y;
		// A little clearance bridges the small visible rock chips.
		float clearance = 0.5f * (Mathf.Max(0f, Jaggedness) + Mathf.Max(0f, FineRoughness));
		float width = Mathf.Min(MaxWidth, SmoothWidthAt(left ? 0 : 1, localY - _scrollDistance) + clearance);
		return ToGlobal(new Vector2(left ? width : GetViewportRect().Size.X - width, localY)).X;
	}

	private Image BuildSection(int side, int top)
	{
		// The overlapping row samples the same coordinates as its neighbour.
		Image image = Image.CreateEmpty(MaxWidth, SectionHeight + 1, false, Image.Format.Rgba8);
		for (int y = 0; y < image.GetHeight(); y++)
		{
			int terrainY = top + y;
			int width = WidthAt(side, terrainY);
			int rockY = 800 + Mathf.PosMod(terrainY, 128);
			for (int x = 0; x < width; x++)
			{
				// Slide the existing rock face with the contour, cropping its
				// outer backing instead of adding projecting caps and ledges.
				int rockX = Mathf.PosMod(x - width + 128, 128);
				Color pixel = _atlas.GetPixel(rockX, rockY);
				if (pixel.A < 0.9f)
					pixel = _atlas.GetPixel(32 + x % 32, 832 + Mathf.PosMod(terrainY, 32));
				if (x >= width - 3)
					pixel = pixel.Darkened((x - (width - 3) + 1) * 0.12f);
				image.SetPixel(x, y, pixel);
			}
		}
		// Machinery sits inside the contour rather than creating sharp peaks.
		if (_random.Randf() < 0.45f)
		{
			int startY = _random.RandiRange(32, 128);
			int available = MaxWidth;
			for (int y = startY; y < startY + 160; y++)
				available = Mathf.Min(available, WidthAt(side, top + y) - 6);
			using Image machine = Image.CreateEmpty(224, 288, false, Image.Format.Rgba8);
			int[] rowWidths = { 6, 6, 6, 7, 7, 7, 5, 5, 5 };
			for (int row = 0; row < rowWidths.Length; row++)
				machine.BlendRect(_atlas, new Rect2I(0, 96 + row * 32, rowWidths[row] * 32, 32), new Vector2I(0, row * 32));
			machine.Resize(124, 160, Image.Interpolation.Nearest);
			image.BlendRect(machine, new Rect2I(0, 0, 124, 160), new Vector2I(available - 124, startY));
		}
		if (side == 1)
			image.FlipX();
		return image;
	}

	public override void _PhysicsProcess(double delta)
	{
		float distance = ScrollSpeed * (float)delta;
		_scrollDistance += distance;
		foreach (Node child in GetChildren())
		{
			if (child is not ForegroundObstacle obstacle || obstacle.IsQueuedForDeletion())
				continue;
			obstacle.Position += Vector2.Down * distance;
			if (obstacle.Position.Y > GetViewportRect().Size.Y + 80f)
			{
				obstacle.QueueFree();
				_sectionCount--;
			}
		}
		for (int side = 0; side < 2; side++)
		{
			while (_nextTop[side] + _scrollDistance >= 0f)
			{
				if (Generating)
				{
					SpawnSection(side);
				}
				else
				{
					// Keep the terrain cursor advancing while paused,
					// otherwise re-enabling would spawn every skipped
					// section at once on the same frame.
					_nextTop[side] -= SectionHeight;
				}
			}
		}
	}

	private void SpawnSection(int side)
	{
		_nextTop[side] -= SectionHeight;
		int top = _nextTop[side];
		using Image image = BuildSection(side, top);
		using var mask = new Bitmap();
		mask.CreateFromImageAlpha(image);
		var obstacle = new ForegroundObstacle
		{
			Name = "ForegroundSection",
			Position = new Vector2(side == 0 ? 0f : GetViewportRect().Size.X - MaxWidth, top + _scrollDistance)
		};
		obstacle.AddChild(new Sprite2D
		{
			Texture = ImageTexture.CreateFromImage(image), Centered = false,
			TextureFilter = TextureFilterEnum.Nearest
		});
		foreach (Vector2[] polygon in mask.OpaqueToPolygons(new Rect2I(Vector2I.Zero, image.GetSize()), 1f))
			obstacle.AddChild(new CollisionPolygon2D { Polygon = polygon });
		AddChild(obstacle);
		_sectionCount++;
	}
}
