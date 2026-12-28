using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.Sprites;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.BuiltIn.Components.Sprites
{
    /// <summary>
    /// Parallax component
    /// </summary>
    /// <remarks>
    /// Draws tiled texture layers that scroll at different speeds relative to the reference position,
    /// using a single instanced draw call. Layers are drawn in order, from far to near.
    /// The scene updates the Reference property to move the layers.
    /// </remarks>
    /// <param name="scene">Scene</param>
    /// <param name="id">Id</param>
    /// <param name="name">Name</param>
    public sealed class Parallax(Scene scene, string id, string name) : Drawable<ParallaxDescription>(scene, id, name)
    {
        /// <summary>
        /// Number of tiles added to cover one screen dimension for a tile size
        /// </summary>
        private const int TilePadding = 2;

        /// <summary>
        /// Layer data
        /// </summary>
        private struct LayerInfo
        {
            /// <summary>
            /// Parallax factor
            /// </summary>
            public Vector2 Factor;
            /// <summary>
            /// Tile size
            /// </summary>
            public Vector2 TileSize;
            /// <summary>
            /// Layer tint color
            /// </summary>
            public Color4 Color;
            /// <summary>
            /// Texture slice index
            /// </summary>
            public uint TextureIndex;
        }

        /// <summary>
        /// Vertex buffer descriptor
        /// </summary>
        private BufferDescriptor vertexBuffer = null;
        /// <summary>
        /// Index buffer descriptor
        /// </summary>
        private BufferDescriptor indexBuffer = null;
        /// <summary>
        /// Instancing buffer descriptor
        /// </summary>
        private BufferDescriptor instancingBuffer = null;
        /// <summary>
        /// Layer textures
        /// </summary>
        private EngineShaderResourceView texture = null;
        /// <summary>
        /// Texture slice count
        /// </summary>
        private int textureCount;
        /// <summary>
        /// Sprite batch drawer
        /// </summary>
        private readonly BuiltInSpriteBatchTexture spriteBatchDrawer = BuiltInShaders.GetDrawer<BuiltInSpriteBatchTexture>();
        /// <summary>
        /// Parallax layers
        /// </summary>
        private LayerInfo[] layers = [];
        /// <summary>
        /// Tiles drawn in the last draw
        /// </summary>
        private int count;

        /// <summary>
        /// Gets the number of parallax layers
        /// </summary>
        public int LayerCount => layers.Length;
        /// <summary>
        /// Gets the number of tiles drawn in the last draw
        /// </summary>
        public int Count => count;
        /// <summary>
        /// Gets the maximum number of tiles in the batch
        /// </summary>
        public int Capacity { get; private set; }
        /// <summary>
        /// Gets whether the internal buffers were ready or not
        /// </summary>
        public bool BuffersReady
        {
            get
            {
                return vertexBuffer?.Ready == true
                    && indexBuffer?.Ready == true && indexBuffer.Count > 0
                    && instancingBuffer?.Ready == true && instancingBuffer.Count > 0;
            }
        }
        /// <summary>
        /// Gets or sets the reference position that moves the layers, in pixels
        /// </summary>
        public Vector2 Reference { get; set; }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                //Remove data from buffer manager
                BufferManager?.RemoveInstancingData(instancingBuffer);
                BufferManager?.RemoveVertexData(vertexBuffer);
                BufferManager?.RemoveIndexData(indexBuffer);

                instancingBuffer = null;
                vertexBuffer = null;
                indexBuffer = null;
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc/>
        public override async Task ReadAssets(ParallaxDescription description)
        {
            await base.ReadAssets(description);

            textureCount = description.Layers?.Length ?? 0;
            layers = new LayerInfo[textureCount];

            for (int i = 0; i < textureCount; i++)
            {
                var layer = description.Layers[i];

                layers[i] = new LayerInfo
                {
                    Factor = layer.Factor,
                    TileSize = new Vector2(Math.Max(layer.TileSize.X, 1f), Math.Max(layer.TileSize.Y, 1f)),
                    Color = layer.Color,
                    TextureIndex = (uint)i,
                };
            }

            Capacity = CalculateCapacity();
            count = 0;

            InitializeBuffers();
            InitializeTexture(description);
        }

        /// <inheritdoc/>
        public override bool Draw(DrawContext context)
        {
            if (!Visible || textureCount == 0 || !BuffersReady)
            {
                return false;
            }

            bool draw = context.ValidateDraw(BlendMode);
            if (!draw)
            {
                return false;
            }

            bool drawn = Draw(context.DeviceContext);

            return base.Draw(context) || drawn;
        }
        /// <summary>
        /// Draws the parallax layers
        /// </summary>
        /// <param name="dc">Device context</param>
        private bool Draw(IEngineDeviceContext dc)
        {
            var data = PrepareTileData();

            if (count == 0)
            {
                return false;
            }

            if (!Game.WriteInstancingData(dc, instancingBuffer, data))
            {
                //Instancing buffer could not be updated: drawing now would place tiles with stale transforms
                MarkWriteError("Instancing buffer write failed during drawing: tiles would be drawn with stale transforms");

                return false;
            }

            ClearWriteError();

            var drawOptions = new DrawOptions
            {
                IndexBuffer = indexBuffer,
                VertexBuffer = vertexBuffer,
                Topology = Topology.TriangleList,
                Instanced = true,
                InstanceCount = (uint)count,
                StartInstanceLocation = instancingBuffer.BufferOffset,
            };

            spriteBatchDrawer.UpdateBatch(texture);

            return spriteBatchDrawer.Draw(dc, drawOptions);
        }
        /// <summary>
        /// Prepares the instancing buffer data with the tiles of every layer
        /// </summary>
        /// <returns>Returns the instancing data for the instancing buffer</returns>
        internal SpriteBatchInstancingData[] PrepareTileData()
        {
            float width = Game.Form.RenderWidth;
            float height = Game.Form.RenderHeight;

            var data = new SpriteBatchInstancingData[Capacity];
            count = 0;

            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];

                //The offset wraps by the tile size, so the grid always starts inside the first tile
                float startX = -PositiveMod(Reference.X * layer.Factor.X, layer.TileSize.X);
                float startY = -PositiveMod(Reference.Y * layer.Factor.Y, layer.TileSize.Y);

                int tilesX = TilesPerDimension(width, layer.TileSize.X);
                int tilesY = TilesPerDimension(height, layer.TileSize.Y);

                for (int ty = 0; ty < tilesY; ty++)
                {
                    for (int tx = 0; tx < tilesX; tx++)
                    {
                        if (count >= Capacity)
                        {
                            break;
                        }

                        var position = new Vector2(startX + tx * layer.TileSize.X, startY + ty * layer.TileSize.Y);

                        //The unit sprite is centered in the origin, so the tile center is the translation
                        var center = Game.Form.ToScreenSpace(position + layer.TileSize * 0.5f);
                        var local = Matrix4x4.Transformation2D(Vector2.Zero, 0f, layer.TileSize, Vector2.Zero, 0f, center);

                        data[count] = new SpriteBatchInstancingData(local, layer.Color, layer.TextureIndex);
                        count++;
                    }
                }
            }

            return data;
        }
        /// <summary>
        /// Gets the number of tiles required to cover a screen dimension
        /// </summary>
        /// <param name="extent">Screen dimension</param>
        /// <param name="tileSize">Tile size along the dimension</param>
        private static int TilesPerDimension(float extent, float tileSize)
        {
            return (int)Math.Ceiling(extent / tileSize) + TilePadding;
        }
        /// <summary>
        /// Calculates the tile capacity of the layers
        /// </summary>
        /// <returns>Returns the tile capacity</returns>
        private int CalculateCapacity()
        {
            float width = Game.Form.RenderWidth;
            float height = Game.Form.RenderHeight;

            int capacity = 0;

            for (int i = 0; i < layers.Length; i++)
            {
                capacity += TilesPerDimension(width, layers[i].TileSize.X)
                    * TilesPerDimension(height, layers[i].TileSize.Y);
            }

            return capacity;
        }
        /// <summary>
        /// Gets a positive remainder
        /// </summary>
        /// <param name="value">Value</param>
        /// <param name="modulus">Modulus</param>
        private static float PositiveMod(float value, float modulus)
        {
            float remainder = value % modulus;

            return remainder < 0f ? remainder + modulus : remainder;
        }
        /// <summary>
        /// Initialize buffers
        /// </summary>
        private void InitializeBuffers()
        {
            var geom = GeometryUtil.CreateUnitSprite();

            instancingBuffer = BufferManager.AddInstancingData<SpriteBatchInstancingData>($"{Name}.Instances", true, (uint)Math.Max(Capacity, 1));
            vertexBuffer = BufferManager.AddVertexData($"{Name}.Vertices", false, VertexPositionTexture.Generate(geom.Vertices, geom.Uvs), instancingBuffer);
            indexBuffer = BufferManager.AddIndexData($"{Name}.Indices", false, geom.Indices);
        }
        /// <summary>
        /// Initialize textures
        /// </summary>
        /// <param name="description">Parallax description</param>
        private void InitializeTexture(ParallaxDescription description)
        {
            if (textureCount == 0)
            {
                return;
            }

            var image = new FileArrayImageContent(description.ContentPath, [.. description.Layers.Select(l => l.Texture)]);
            texture = Game.ResourceManager.RequestResource(image);
        }
    }
}