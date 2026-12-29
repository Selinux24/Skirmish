using Engine.BuiltIn.Drawers;
using Engine.BuiltIn.Drawers.Fonts;
using Engine.BuiltIn.Format;
using Engine.Common;
using Engine.Mathematics;
using Engine.UI;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Engine.BuiltIn.UI
{
    /// <summary>
    /// Text drawer
    /// </summary>
    /// <remarks>
    /// Constructor
    /// </remarks>
    /// <param name="scene">Scene</param>
    /// <param name="id">Id</param>
    /// <param name="name">Name</param>
    /// <param name="maxTextLength">Maximum text length</param>
    class TextDrawer(Scene scene, string id, string name, int maxTextLength) : Drawable<FontDescription>(scene, id, name)
    {
        /// <summary>
        /// Maximum text length
        /// </summary>
        private readonly int maxTextLength = maxTextLength;

        /// <summary>
        /// Vertex buffer descriptor
        /// </summary>
        private BufferDescriptor vertexBuffer = null;
        /// <summary>
        /// Index buffer descriptor
        /// </summary>
        private BufferDescriptor indexBuffer = null;
        /// <summary>
        /// Index count
        /// </summary>
        private uint indexDrawCount = 0;
        /// <summary>
        /// Text index count without shadow
        /// </summary>
        private uint foreGroundIndexCount = 0;
        /// <summary>
        /// Sentence descriptor
        /// </summary>
        private FontMapSentenceDescriptor<VertexFont> sentenceDescriptor = FontMapSentenceDescriptor<VertexFont>.Create(maxTextLength);

        /// <summary>
        /// Font map
        /// </summary>
        private FontMap<VertexFont> fontMap = null;
        /// <summary>
        /// Base line threshold
        /// </summary>
        private float baseLineThr = 0;
        /// <summary>
        /// Text
        /// </summary>
        private string text = null;
        /// <summary>
        /// Text fore color
        /// </summary>
        private Color4 textColor;
        /// <summary>
        /// Text shadow color
        /// </summary>
        private Color4 shadowColor;

        /// <summary>
        /// Horizontal align
        /// </summary>
        private TextHorizontalAlign horizontalAlign = TextHorizontalAlign.Left;
        /// <summary>
        /// Vertical align
        /// </summary>
        private TextVerticalAlign verticalAlign = TextVerticalAlign.Middle;
        /// <summary>
        /// Update internals flag
        /// </summary>
        private bool updateInternals = false;
        /// <summary>
        /// Mapping complete flag
        /// </summary>
        /// <remarks>
        /// When the mapping could not add all the characters to the sentence descriptor,
        /// the text is incomplete: writing it must not clear the write error state
        /// </remarks>
        private bool mappingComplete = true;
        /// <summary>
        /// Font drawer
        /// </summary>
        private readonly BuiltInFonts fontDrawer = BuiltInShaders.GetDrawer<BuiltInFonts>();

        /// <summary>
        /// Manipulator
        /// </summary>
        protected Manipulator2D Manipulator { get; private set; }
        /// <summary>
        /// Shadow manipulator
        /// </summary>
        protected Manipulator2D ShadowManipulator { get; private set; }

        /// <summary>
        /// Gets or sets text to draw
        /// </summary>
        public string Text
        {
            get
            {
                return text;
            }
            set
            {
                if (string.Equals(text, value))
                {
                    return;
                }

                text = value;

                updateInternals = true;
            }
        }
        /// <summary>
        /// Parsed text
        /// </summary>
        public string ParsedText { get; protected set; }
        /// <summary>
        /// Gets or sets the horizontal align
        /// </summary>
        public TextHorizontalAlign HorizontalAlign
        {
            get
            {
                return horizontalAlign;
            }
            set
            {
                if (horizontalAlign != value)
                {
                    horizontalAlign = value;

                    updateInternals = true;
                }
            }
        }
        /// <summary>
        /// Gets or sets the vertical align
        /// </summary>
        public TextVerticalAlign VerticalAlign
        {
            get
            {
                return verticalAlign;
            }
            set
            {
                if (verticalAlign != value)
                {
                    verticalAlign = value;

                    updateInternals = true;
                }
            }
        }
        /// <summary>
        /// Gets the text total mapped size
        /// </summary>
        public Vector2 TextSize { get; protected set; }
        /// <summary>
        /// Use the texure color flag
        /// </summary>
        public bool UseTextureColor { get; set; } = false;
        /// <summary>
        /// Gets or sets text fore color
        /// </summary>
        public Color4 ForeColor
        {
            get
            {
                return textColor;
            }
            set
            {
                if (textColor != value)
                {
                    textColor = value;

                    updateInternals = true;
                }
            }
        }
        /// <summary>
        /// Gets or sets text shadow color
        /// </summary>
        public Color4 ShadowColor
        {
            get
            {
                return shadowColor;
            }
            set
            {
                if (shadowColor != value)
                {
                    shadowColor = value;

                    updateInternals = true;
                }
            }
        }
        /// <summary>
        /// Alpha color component
        /// </summary>
        public float Alpha { get; set; } = 1f;
        /// <summary>
        /// Gets or sets relative position of shadow
        /// </summary>
        public Vector2 ShadowDelta { get; set; }
        /// <summary>
        /// Gets or sets the text color alpha multiplier
        /// </summary>
        public float AlphaMultplier { get; set; } = 1.2f;
        /// <summary>
        /// Half pixel removed from the text position to keep it on pixel boundaries
        /// </summary>
        private static readonly Vector2 HalfPixel = new(0.5f);
        /// <summary>
        /// Fine sampling
        /// </summary>
        /// <remarks>
        /// If deactivated, the font will be drawn with a point sampler. Otherwise, a linear sampler will be used.
        /// Deactivate for thin fonts.
        /// </remarks>
        public bool FineSampling { get; set; }
        /// <summary>
        /// Gets whether the internal buffers were ready or not
        /// </summary>
        public bool BuffersReady
        {
            get
            {
                return vertexBuffer?.Ready == true && indexBuffer?.Ready == true;
            }
        }
        /// <summary>
        /// Clipping rectangle
        /// </summary>
        /// <remarks>Defines an area outside which all text is clipped</remarks>
        public RectI? ClippingRectangle { get; set; } = null;
        /// <summary>
        /// Parent control
        /// </summary>
        public IUIControl Parent { get; set; } = null;

        /// <summary>
        /// Destructor
        /// </summary>
        ~TextDrawer()
        {
            // Finalizer calls Dispose(false)  
            Dispose(false);
        }
        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                //Remove data from buffer manager
                BufferManager?.RemoveVertexData(vertexBuffer);
                BufferManager?.RemoveIndexData(indexBuffer);
            }

            base.Dispose(disposing);
        }

        /// <inheritdoc/>
        public override async Task ReadAssets(FontDescription description)
        {
            await base.ReadAssets(description);

            Manipulator = new Manipulator2D(Game);
            ShadowManipulator = new Manipulator2D(Game);

            var generator = FontMapKeycodeGenerator.DefaultWithCustom(Description.CustomKeycodes);

            if (!string.IsNullOrWhiteSpace(Description.FontFileName) && !string.IsNullOrWhiteSpace(Description.ContentPath))
            {
                fontMap = FontMap<VertexFont>.FromFile(Game, Description.ContentPath, generator, Description.FontFileName, Description.FontSize, Description.Style);
            }
            else if (!Description.FontMapping.IsEmpty)
            {
                fontMap = FontMap<VertexFont>.FromMap(Game, Description.ContentPath, Description.FontMapping);
            }
            else if (!string.IsNullOrWhiteSpace(Description.FontFamily))
            {
                fontMap = FontMap<VertexFont>.FromFamily(Game, generator, Description.FontFamily, Description.FontSize, Description.Style);
            }

            vertexBuffer = BufferManager.AddVertexData(Name, true, sentenceDescriptor.Vertices);
            indexBuffer = BufferManager.AddIndexData(Name, true, sentenceDescriptor.Indices);

            //Text set before the font map was available must be mapped now
            updateInternals = true;

            UseTextureColor = Description.UseTextureColor;
            FineSampling = Description.FineSampling;

            if (Description.LineAdjust)
            {
                baseLineThr = GetLineHeight() * 0.1666f; // --> 0.3333f * 0.5f
            }
        }

        /// <inheritdoc/>
        public override void Update(UpdateContext context)
        {
            base.Update(context);

            if (!Active)
            {
                return;
            }

            if (updateInternals && MapText())
            {
                updateInternals = false;

                //If the mapping could not be done (font map not available yet), keep the flag and retry on the next update
            }

            var renderArea = GetRenderArea();

            var sca = Vector2.One * (Parent?.AbsoluteScale ?? 1f);
            float rot = Parent?.AbsoluteRotation ?? 0f;

            //The manipulator adds half of its size to the position, and the text drawer keeps the
            //default unit size, so the half pixel is removed to keep the text on pixel boundaries
            var pos = renderArea.Center - HalfPixel;
            pos.Y += baseLineThr;

            // Apply scroll if any
            pos = ApplyScroll(pos, renderArea);

            //Keep the origin on the half pixel grid: after the manipulator adds its half unit size,
            //the text must land on integer screen pixels, otherwise the point sampler shifts glyphs
            pos.X = MathF.Floor(pos.X + HalfPixel.X) - HalfPixel.X;
            pos.Y = MathF.Floor(pos.Y + HalfPixel.Y) - HalfPixel.Y;

            var parentPos = Parent?.GetTransformationPivot();

            // Calculate new transforms
            Manipulator.SetScale(sca);
            Manipulator.SetRotation(rot);
            Manipulator.SetPosition(pos);
            Manipulator.Update2D(parentPos);

            if (ShadowColor != Color4.Transparent)
            {
                ShadowManipulator.SetScale(sca);
                ShadowManipulator.SetRotation(rot);
                ShadowManipulator.SetPosition(pos + ShadowDelta);
                ShadowManipulator.Update2D(parentPos);
            }
        }
        /// <summary>
        /// Apply the scroll transformation to the text position
        /// </summary>
        /// <param name="pos">Text position</param>
        /// <param name="renderArea">Text render area</param>
        /// <returns>Returns the transformed position</returns>
        private Vector2 ApplyScroll(Vector2 pos, Rect renderArea)
        {
            if (Parent is not IScrollable ta)
            {
                return pos;
            }

            if (ta.Scroll == ScrollModes.None)
            {
                return pos;
            }

            ClippingRectangle = renderArea;

            pos.X -= ta.Scroll.HasFlag(ScrollModes.Horizontal) ? ta.ScrollHorizontalOffset : 0f;
            pos.Y -= ta.Scroll.HasFlag(ScrollModes.Vertical) ? ta.ScrollVerticalOffset : 0f;

            return pos;
        }
        /// <summary>
        /// Sets the update internals flag to true
        /// </summary>
        public void UpdateInternals()
        {
            updateInternals = true;
        }

        /// <inheritdoc/>
        public override bool Draw(DrawContext context)
        {
            if (!Visible)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            if (!mappingComplete)
            {
                //An incomplete mapping leaves the component in error state (MarkWriteError was already
                //raised during mapping): draw nothing at all instead of painting the truncated prefix
                return false;
            }

            if (fontMap == null)
            {
                //Make this skip observable: without a font map the text can never be drawn
                const string details = "Font map is not available: check the font description (file name, mapping or family)";

                Game.RaiseBufferWriteError(Name, -1, BufferWriteErrorReason.FontMapNotLoaded, details);
                MarkWriteError(details);

                return false;
            }

            if (!BuffersReady)
            {
                //Make this skip observable: text buffers stuck in a pending request would otherwise never draw
                var notReadyDetails = $"Text buffers are not ready (vertex: {vertexBuffer?.BufferDescriptionIndex ?? -1}, index: {indexBuffer?.BufferDescriptionIndex ?? -1})";

                Game.RaiseBufferWriteError(Name, vertexBuffer?.BufferDescriptionIndex ?? indexBuffer?.BufferDescriptionIndex ?? -1, BufferWriteErrorReason.DescriptorNotReady, notReadyDetails);
                MarkWriteError(notReadyDetails);

                return false;
            }

            bool draw = context.ValidateDraw(BlendMode, true);
            if (!draw)
            {
                return false;
            }

            var dc = context.DeviceContext;

            if (!WriteBuffers(dc))
            {
                //Do not draw with stale buffer data (it can leave characters with missing triangles)
                return false;
            }

            var state = new BuiltInFontState
            {
                Alpha = Alpha * AlphaMultplier,
                UseColor = UseTextureColor,
                UseRectangle = ClippingRectangle.HasValue,
                FineSampling = FineSampling,
                FontTexture = fontMap.Texture,
                ClippingRectangle = ClippingRectangle ?? RectI.Empty,
            };
            fontDrawer.UpdateFont(dc, state);

            uint count = foreGroundIndexCount;

            bool drawn = false;

            if (ShadowColor != Color4.Transparent)
            {
                //Draw with shadows
                uint offset = foreGroundIndexCount;
                count = indexDrawCount - foreGroundIndexCount;

                fontDrawer.UpdateText(dc, ShadowManipulator.LocalTransform);

                var shOptions = new DrawOptions
                {
                    IndexBuffer = indexBuffer,
                    IndexDrawCount = count,
                    IndexBufferOffset = offset,
                    Topology = Topology.TriangleList,
                    VertexBuffer = vertexBuffer,
                };
                drawn = fontDrawer.Draw(context.DeviceContext, shOptions);
            }

            fontDrawer.UpdateText(dc, Manipulator.LocalTransform);

            var opOptions = new DrawOptions
            {
                IndexBuffer = indexBuffer,
                IndexDrawCount = count,
                IndexBufferOffset = 0,
                Topology = Topology.TriangleList,
                VertexBuffer = vertexBuffer,
            };
            return fontDrawer.Draw(dc, opOptions) || drawn;
        }
        /// <summary>
        /// Writes text data into buffers
        /// </summary>
        /// <param name="dc">Device context</param>
        private bool WriteBuffers(IEngineDeviceContext dc)
        {
            VertexFont[] vBuffer = [.. sentenceDescriptor.Vertices.Take((int)sentenceDescriptor.VertexCount)];
            uint[] iBuffer = [.. sentenceDescriptor.Indices.Take((int)sentenceDescriptor.IndexCount)];

            bool vertsWrited = Game.WriteVertexBuffer(dc, vertexBuffer, vBuffer);
            bool idxWrited = Game.WriteIndexBuffer(dc, indexBuffer, iBuffer);
            if (!vertsWrited || !idxWrited)
            {
                //Buffers could not be updated: drawing now would use stale data from previous frames
                MarkWriteError($"Text buffer write failed (vertex: {(vertsWrited ? "written" : "failed")}, index: {(idxWrited ? "written" : "failed")})");

                return false;
            }

            indexDrawCount = sentenceDescriptor.IndexCount;

            if (mappingComplete)
            {
                //Only a complete mapping restores the clean state: writing incomplete data
                //successfully does not mean the text is correct
                ClearWriteError();
            }

            return true;
        }

        /// <summary>
        /// Map text
        /// </summary>
        /// <returns>True when the text mapping could be produced</returns>
        private bool MapText()
        {
            if (fontMap == null)
            {
                //Make this failure observable: the update flag is kept so the text is mapped
                //as soon as the font map becomes available
                MarkWriteError("Font map is not available: check the font description (file name, mapping or family)");

                return false;
            }

            sentenceDescriptor.Clear();

            foreGroundIndexCount = 0;

            var parsed = FontMapParser.ParseSentence(text, textColor, shadowColor);
            ParsedText = parsed.Text;

            var renderArea = GetRenderArea();

            bool complete = fontMap.MapSentence(
                parsed,
                false,
                renderArea.Width,
                ref sentenceDescriptor);

            foreGroundIndexCount = sentenceDescriptor.IndexCount;

            TextSize = sentenceDescriptor.GetSize();

            if (ShadowColor != Color4.Transparent)
            {
                complete &= fontMap.MapSentence(
                    parsed,
                    true,
                    renderArea.Width,
                    ref sentenceDescriptor);
            }

            sentenceDescriptor.Adjust(renderArea, horizontalAlign, verticalAlign);

            mappingComplete = complete;

            if (!complete)
            {
                //Make this failure observable: some characters were dropped and the drawn text
                //would be incomplete even though the buffer writes succeed
                MarkWriteError("Text mapping is incomplete: some characters could not be added to the text buffers (text may exceed the maximum length)");
            }

            return true;
        }
        /// <summary>
        /// Gets the render area in absolute coordinates from screen origin
        /// </summary>
        /// <returns>Returns the render area</returns>
        private Rect GetRenderArea()
        {
            return Parent?.GetRenderArea(true) ?? Game.Form.RenderRectangle;
        }

        /// <summary>
        /// Measures the specified text
        /// </summary>
        /// <param name="text">Text</param>
        /// <param name="horizontalAlign">Horizontal align</param>
        /// <param name="verticalAlign">Vertical align</param>
        /// <returns>Returns a size vector where X is the width, and Y is the height</returns>
        public Vector2 MeasureText(string text, TextHorizontalAlign horizontalAlign, TextVerticalAlign verticalAlign)
        {
            if (fontMap == null)
            {
                return Vector2.Zero;
            }

            if (string.IsNullOrEmpty(text))
            {
                return Vector2.Zero;
            }

            var desc = FontMapSentenceDescriptor<VertexFont>.Create(maxTextLength);

            var parsed = FontMapParser.ParseSentence(text, ForeColor, ShadowColor);

            var renderArea = GetRenderArea();

            fontMap.MapSentence(
                parsed,
                false,
                renderArea.Width,
                ref desc);

            desc.Adjust(renderArea, horizontalAlign, verticalAlign);

            return desc.GetSize();
        }
        /// <summary>
        /// Gets the single line height
        /// </summary>
        public float GetLineHeight()
        {
            return fontMap?.GetSpaceSize().Y ?? 0;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return ParsedText;
        }
    }
}
