using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.Sprites;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Content;
using Engine.Mathematics;
using System.Threading.Tasks;

namespace Engine.BuiltIn.Components.Sprites
{
    /// <summary>
    /// Sprite batch component
    /// </summary>
    /// <remarks>
    /// Draws many sprites using a single instanced draw call.
    /// The sprites are added to the batch and drawn together in the batch draw.
    /// A batch without textures draws colored sprites only, with the tint color as the sprite color.
    /// </remarks>
    /// <param name="scene">Scene</param>
    /// <param name="id">Id</param>
    /// <param name="name">Name</param>
    public sealed class SpriteBatch(Scene scene, string id, string name) : Drawable<SpriteBatchDescription>(scene, id, name)
    {
        /// <summary>
        /// Sprite data stored in the batch
        /// </summary>
        public struct SpriteInfo(Vector2 position, Vector2 size, float rotation, Color4 color, uint textureIndex)
        {
            /// <summary>
            /// Sprite position (top-left corner)
            /// </summary>
            public Vector2 Position { get; set; } = position;
            /// <summary>
            /// Sprite size
            /// </summary>
            public Vector2 Size { get; set; } = size;
            /// <summary>
            /// Sprite rotation in radians
            /// </summary>
            public float Rotation { get; set; } = rotation;
            /// <summary>
            /// Sprite color
            /// </summary>
            public Color4 Color { get; set; } = color;
            /// <summary>
            /// Texture slice index
            /// </summary>
            public uint TextureIndex { get; set; } = textureIndex;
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
        /// Batch textures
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
        /// Color sprite batch drawer
        /// </summary>
        private readonly BuiltInSpriteBatchColor spriteBatchColorDrawer = BuiltInShaders.GetDrawer<BuiltInSpriteBatchColor>();
        /// <summary>
        /// Batch sprites
        /// </summary>
        private SpriteInfo[] sprites = [];
        /// <summary>
        /// Batch sprite count
        /// </summary>
        private int count;
        /// <summary>
        /// Color used by the sprites that do not specify one
        /// </summary>
        private Color4 defaultColor = Color4.White;

        /// <summary>
        /// Gets the number of sprites in the batch
        /// </summary>
        public int Count
        {
            get
            {
                return count;
            }
        }
        /// <summary>
        /// Gets the maximum number of sprites in the batch
        /// </summary>
        public int Capacity { get; private set; }
        /// <summary>
        /// Gets whether the batch sprites are textured or not
        /// </summary>
        public bool Textured { get; private set; }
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
        public override async Task ReadAssets(SpriteBatchDescription description)
        {
            await base.ReadAssets(description);

            defaultColor = description.DefaultColor;
            textureCount = description.Textures?.Length ?? 0;
            Capacity = description.Capacity > 0 ? description.Capacity : 0;
            Textured = textureCount != 0;

            sprites = new SpriteInfo[Capacity];
            count = 0;

            InitializeBuffers(Textured);
            InitializeTexture(description);
        }

        /// <summary>
        /// Adds a sprite to the batch
        /// </summary>
        /// <param name="position">Sprite position (top-left corner)</param>
        /// <param name="size">Sprite size</param>
        /// <param name="textureIndex">Texture slice index</param>
        /// <param name="color">Sprite color. Uses the default color when not specified</param>
        /// <param name="rotation">Sprite rotation in radians</param>
        /// <returns>Returns the sprite index into the batch, -1 when the batch is full</returns>
        public int Add(Vector2 position, Vector2 size, uint textureIndex = 0, Color4? color = null, float rotation = 0f)
        {
            if (count >= sprites.Length)
            {
                return -1;
            }

            sprites[count] = new SpriteInfo(position, size, rotation, color ?? defaultColor, textureIndex);

            count++;

            return count - 1;
        }
        /// <summary>
        /// Sets a sprite position
        /// </summary>
        /// <param name="index">Sprite index</param>
        /// <param name="position">Sprite position (top-left corner)</param>
        public void SetPosition(int index, Vector2 position)
        {
            if (IsIndexValid(index))
            {
                sprites[index].Position = position;
            }
        }
        /// <summary>
        /// Sets a sprite size
        /// </summary>
        /// <param name="index">Sprite index</param>
        /// <param name="size">Sprite size</param>
        public void SetSize(int index, Vector2 size)
        {
            if (IsIndexValid(index))
            {
                sprites[index].Size = size;
            }
        }
        /// <summary>
        /// Sets a sprite rotation
        /// </summary>
        /// <param name="index">Sprite index</param>
        /// <param name="rotation">Sprite rotation in radians</param>
        public void SetRotation(int index, float rotation)
        {
            if (IsIndexValid(index))
            {
                sprites[index].Rotation = rotation;
            }
        }
        /// <summary>
        /// Sets a sprite color
        /// </summary>
        /// <param name="index">Sprite index</param>
        /// <param name="color">Sprite color</param>
        public void SetColor(int index, Color4 color)
        {
            if (IsIndexValid(index))
            {
                sprites[index].Color = color;
            }
        }
        /// <summary>
        /// Sets a sprite texture slice
        /// </summary>
        /// <param name="index">Sprite index</param>
        /// <param name="textureIndex">Texture slice index</param>
        public void SetTextureIndex(int index, uint textureIndex)
        {
            if (IsIndexValid(index))
            {
                sprites[index].TextureIndex = textureIndex;
            }
        }
        /// <summary>
        /// Removes all the sprites from the batch
        /// </summary>
        public void Clear()
        {
            count = 0;
        }
        /// <summary>
        /// Gets the data of a sprite in the batch
        /// </summary>
        /// <param name="index">Sprite index</param>
        /// <param name="sprite">Returns the sprite data</param>
        /// <returns>Returns whether the sprite index is valid</returns>
        public bool TryGet(int index, out SpriteInfo sprite)
        {
            if (IsIndexValid(index))
            {
                sprite = sprites[index];

                return true;
            }

            sprite = default;

            return false;
        }

        /// <inheritdoc/>
        public override bool Draw(DrawContext context)
        {
            if (!Visible || count == 0 || !BuffersReady)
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
        /// Draws the batch sprites
        /// </summary>
        /// <param name="dc">Device context</param>
        private bool Draw(IEngineDeviceContext dc)
        {
            var data = PrepareInstancingData();

            if (!Game.WriteInstancingData(dc, instancingBuffer, data))
            {
                //Instancing buffer could not be updated: drawing now would place sprites with stale transforms
                MarkWriteError("Instancing buffer write failed during drawing: sprites would be drawn with stale transforms");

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

            if (Textured)
            {
                spriteBatchDrawer.UpdateBatch(texture);

                return spriteBatchDrawer.Draw(dc, drawOptions);
            }

            //The color drawer does not sample any texture, so no texture resource view is bound
            return spriteBatchColorDrawer.Draw(dc, drawOptions);
        }
        /// <summary>
        /// Prepares the instancing buffer data
        /// </summary>
        /// <returns>Returns the instancing data for the instancing buffer</returns>
        internal SpriteBatchInstancingData[] PrepareInstancingData()
        {
            var data = new SpriteBatchInstancingData[count];

            for (int i = 0; i < count; i++)
            {
                var sprite = sprites[i];

                //The unit sprite is centered in the origin, so the sprite center is the translation
                //and the rotation pivots over it. Same transform as Manipulator2D.Update2D
                var center = Game.Form.ToScreenSpace(sprite.Position + sprite.Size * 0.5f);
                var local = Matrix4x4.Transformation2D(Vector2.Zero, 0f, sprite.Size, Vector2.Zero, sprite.Rotation, center);

                var textureIndex = sprite.TextureIndex;
                if (textureCount > 0 && textureIndex >= (uint)textureCount)
                {
                    textureIndex = (uint)(textureCount - 1);
                }

                //Per-instance data is row major in the shader, unlike the per-sprite constant buffer,
                //which stores the transposed transform
                data[i] = new SpriteBatchInstancingData(local, sprite.Color, textureIndex);
            }

            return data;
        }
        /// <summary>
        /// Checks whether a sprite index is valid
        /// </summary>
        /// <param name="index">Sprite index</param>
        private bool IsIndexValid(int index)
        {
            return index >= 0 && index < count;
        }
        /// <summary>
        /// Initialize buffers
        /// </summary>
        /// <param name="textured">Use a textured vertex buffer</param>
        private void InitializeBuffers(bool textured)
        {
            var geom = GeometryUtil.CreateUnitSprite();

            instancingBuffer = BufferManager.AddInstancingData<SpriteBatchInstancingData>($"{Name}.Instances", true, (uint)Capacity);

            //The color path does not sample textures, so texture coordinates are not stored
            if (textured)
            {
                vertexBuffer = BufferManager.AddVertexData($"{Name}.Vertices", false, VertexPositionTexture.Generate(geom.Vertices, geom.Uvs), instancingBuffer);
            }
            else
            {
                vertexBuffer = BufferManager.AddVertexData($"{Name}.Vertices", false, VertexPositionColor.Generate(geom.Vertices, Color4.White), instancingBuffer);
            }

            indexBuffer = BufferManager.AddIndexData($"{Name}.Indices", false, geom.Indices);
        }
        /// <summary>
        /// Initialize textures
        /// </summary>
        /// <param name="description">Sprite batch description</param>
        private void InitializeTexture(SpriteBatchDescription description)
        {
            if (textureCount == 0)
            {
                return;
            }

            var image = new FileArrayImageContent(description.ContentPath, description.Textures);
            texture = Game.ResourceManager.RequestResource(image);
        }
    }
}