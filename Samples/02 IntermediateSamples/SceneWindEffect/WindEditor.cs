using Engine;
using Engine.BuiltIn.Components.Foliage;
using Engine.BuiltIn.UI;
using Engine.Mathematics;
using Engine.UI;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace IntermediateSamples.SceneWindEffect
{
    /// <summary>
    /// Wind parameters editor panel
    /// </summary>
    class WindEditor(Scene scene)
    {
        private const float HorizontalMarging = 20f;
        private const float VerticalMarging = 12f;
        private const float VerticalPadding = 6f;

        private readonly Scene scene = scene;

        private UIPanel panel = null;
        private UITextArea title = null;
        private readonly List<Row> rows = [];

        private bool initialized = false;
        private bool visible = false;

        /// <summary>
        /// Editor row: caption, value and slider
        /// </summary>
        private sealed class Row
        {
            public UITextArea Caption;
            public UITextArea Value;
            public UISlider Slider;
        }

        /// <summary>
        /// Editor top-left position. X is recomputed to keep the panel right aligned and the panel height stretches down to the bottom of the screen
        /// </summary>
        public Vector2 Position { get; set; } = new(420f, 60f);
        /// <summary>
        /// Editor width
        /// </summary>
        public float Width { get; set; } = 300f;
        /// <summary>
        /// Editor visible
        /// </summary>
        public bool Visible
        {
            get
            {
                return visible;
            }
            set
            {
                if (visible == value)
                {
                    return;
                }

                visible = value;

                UpdateLayout();
            }
        }

        /// <summary>
        /// Initializes the editor
        /// </summary>
        /// <param name="font">Font</param>
        /// <param name="parameters">Wind parameters instance: used for the initial slider values and mutated in place by the shape sliders</param>
        /// <param name="initialAngleDegrees">Initial direction angle, in degrees</param>
        /// <param name="initialStrength">Initial wind strength</param>
        /// <param name="setAngleDegrees">Direction angle callback, in degrees</param>
        /// <param name="setStrength">Strength callback</param>
        public async Task Initialize(FontDescription font, WindParameters parameters, float initialAngleDegrees, float initialStrength, Action<float> setAngleDegrees, Action<float> setStrength)
        {
            var panelColor = UIConfiguration.BaseColor;
            panelColor.Alpha = 0.85f;
            var panelDesc = UIPanelDescription.Default(panelColor);
            panelDesc.StartsVisible = false;

            panel = await scene.AddComponentUI<UIPanel, UIPanelDescription>("WindEditor.Panel", "WindEditor.Panel", panelDesc, Scene.LayerUI);

            var titleDesc = UITextAreaDescription.Default(font, "Wind parameters");
            titleDesc.StartsVisible = false;

            title = await scene.AddComponentUI<UITextArea, UITextAreaDescription>("WindEditor.Title", "WindEditor.Title", titleDesc, Scene.LayerUI + 1);

            const string fmt0 = "{0:F0}";
            const string fmt2 = "{0:F2}";
            const string fmt3 = "{0:F3}";

            await AddRow(font, "Direction", 0f, 360f, 1f, fmt0, initialAngleDegrees, setAngleDegrees);
            await AddRow(font, "Strength", 0f, 15f, 0.05f, fmt2, initialStrength, setStrength);
            await AddRow(font, "GustSpeed", 0f, 2f, 0.01f, fmt2, parameters.GustSpeed, v => parameters.GustSpeed = v);
            await AddRow(font, "GustDepth", 0f, 1f, 0.01f, fmt2, parameters.GustDepth, v => parameters.GustDepth = v);
            await AddRow(font, "GustWaveLength", 0f, 0.5f, 0.005f, fmt3, parameters.GustWaveLength, v => parameters.GustWaveLength = v);
            await AddRow(font, "SwaySpeed", 0f, 6f, 0.05f, fmt2, parameters.SwaySpeed, v => parameters.SwaySpeed = v);
            await AddRow(font, "SwayWaveLength", 0f, 3f, 0.05f, fmt2, parameters.SwayWaveLength, v => parameters.SwayWaveLength = v);
            await AddRow(font, "SwayAmplitude", 0f, 3f, 0.05f, fmt2, parameters.SwayAmplitude, v => parameters.SwayAmplitude = v);
            await AddRow(font, "Octave2Speed", 0f, 8f, 0.05f, fmt2, parameters.Octave2Speed, v => parameters.Octave2Speed = v);
            await AddRow(font, "Octave2Amplitude", 0f, 2f, 0.05f, fmt2, parameters.Octave2Amplitude, v => parameters.Octave2Amplitude = v);

            initialized = true;

            UpdateLayout();
        }

        private async Task AddRow(FontDescription font, string label, float min, float max, float step, string format, float initial, Action<float> setValue)
        {
            var captionDesc = UITextAreaDescription.Default(font, label);
            captionDesc.StartsVisible = false;

            var caption = await scene.AddComponentUI<UITextArea, UITextAreaDescription>($"WindEditor.Caption.{label}", $"Caption.{label}", captionDesc, Scene.LayerUI + 1);

            var valueDesc = UITextAreaDescription.Default(font);
            valueDesc.StartsVisible = false;

            var value = await scene.AddComponentUI<UITextArea, UITextAreaDescription>($"WindEditor.Value.{label}", $"Value.{label}", valueDesc, Scene.LayerUI + 1);
            value.GrowControlWithText = true;

            var sliderDesc = UISliderDescription.Default(1);
            sliderDesc.Height = 20;
            sliderDesc.Width = 200;
            sliderDesc.Minimum = min;
            sliderDesc.Maximum = max;
            sliderDesc.Step = step;
            sliderDesc.StartsVisible = false;

            var slider = await scene.AddComponentUI<UISlider, UISliderDescription>($"WindEditor.Slider.{label}", $"Slider.{label}", sliderDesc, Scene.LayerUI + 1);

            slider.OnValueChanged = (index, v) =>
            {
                value.Text = string.Format(format, v);
                setValue(v);
            };

            rows.Add(new Row { Caption = caption, Value = value, Slider = slider });

            slider.SetValue(0, initial);
        }
        /// <summary>
        /// Syncs the direction and strength sliders with the scene values
        /// </summary>
        /// <param name="angleDegrees">Direction angle in degrees</param>
        /// <param name="strength">Wind strength</param>
        public void SyncBase(float angleDegrees, float strength)
        {
            if (!initialized)
            {
                return;
            }

            SyncSliderValue(rows[0].Slider, angleDegrees);
            SyncSliderValue(rows[1].Slider, strength);
        }
        /// <summary>
        /// Sets a slider value only when it differs, since SetValue always raises OnValueChanged
        /// </summary>
        private static void SyncSliderValue(UISlider slider, float value)
        {
            if (Math.Abs(slider.GetValue(0) - value) > 1e-3f)
            {
                slider.SetValue(0, value);
            }
        }
        /// <summary>
        /// Updates the editor layout
        /// </summary>
        public void UpdateLayout()
        {
            if (!initialized)
            {
                return;
            }

            var position = Position;
            position.X = scene.Game.Form.RenderWidth - Width;

            float top = position.Y + VerticalMarging;
            float left = position.X + HorizontalMarging;
            float width = Width - (HorizontalMarging * 2);

            title.SetPosition(left, top);
            title.Width = width;
            title.Visible = visible;

            top += VerticalPadding + title.Height;

            foreach (var row in rows)
            {
                row.Caption.SetPosition(left, top);
                row.Caption.Width = width;
                row.Caption.Visible = visible;

                row.Value.GrowControlWithText = true;
                row.Value.SetPosition(left + width - row.Value.Width, top);
                row.Value.Visible = visible;

                top += VerticalPadding + row.Caption.Height;

                row.Slider.SetPosition(left, top);
                row.Slider.Width = width;
                row.Slider.Visible = visible;

                top += VerticalPadding + row.Slider.Height;
            }

            panel.SetPosition(position);
            panel.Width = Width;
            panel.Height = scene.Game.Form.RenderHeight - position.Y;
            panel.Visible = visible;
        }
    }
}