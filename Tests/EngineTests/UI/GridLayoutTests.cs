using Engine;
using Engine.Mathematics;
using Engine.UI;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests.UI
{
    /// <summary>
    /// Tests for the grid layout helper
    /// </summary>
    /// <remarks>
    /// The struct exposes the preset factories, the configurable properties and the layout
    /// update algorithm, which computes the rows, columns and cell size from the fit type and
    /// positions every control inside the bounds using the spacing and padding
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class GridLayoutTests
    {
        public TestContext TestContext { get; set; }

        const float Tolerance = 1e-3f;

        /// <summary>
        /// Creates a control mock that records the position calls and stores width and height
        /// </summary>
        static Mock<IUIControl> MockControl(Action<float, float> onSetPosition)
        {
            var mock = new Mock<IUIControl>();
            mock.SetupProperty(c => c.Width);
            mock.SetupProperty(c => c.Height);
            mock.Setup(c => c.SetPosition(It.IsAny<float>(), It.IsAny<float>()))
                .Callback((float x, float y) => onSetPosition(x, y));

            return mock;
        }

        #region Preset factories

        /// <summary>
        /// The default preset must not fit anything
        /// </summary>
        [TestMethod()]
        public void Default_ShouldDisableFit()
        {
            // Act
            var layout = GridLayout.Default;

            // Assert
            Assert.AreEqual(GridFitTypes.None, layout.FitType, "The default fit type must be none");
            Assert.IsFalse(layout.FitX, "The default preset must not fit x");
            Assert.IsFalse(layout.FitY, "The default preset must not fit y");
        }

        /// <summary>
        /// The uniform preset must fit both axes with the uniform fit type
        /// </summary>
        [TestMethod()]
        public void Uniform_ShouldFitBothAxes()
        {
            // Act
            var layout = GridLayout.Uniform;

            // Assert
            Assert.AreEqual(GridFitTypes.Uniform, layout.FitType, "The uniform fit type must be uniform");
            Assert.IsTrue(layout.FitX, "The uniform preset must fit x");
            Assert.IsTrue(layout.FitY, "The uniform preset must fit y");
        }

        /// <summary>
        /// The width preset must fit both axes with the width fit type
        /// </summary>
        [TestMethod()]
        public void Width_ShouldFitBothAxes()
        {
            // Act
            var layout = GridLayout.Width;

            // Assert
            Assert.AreEqual(GridFitTypes.Width, layout.FitType, "The width fit type must be width");
            Assert.IsTrue(layout.FitX, "The width preset must fit x");
            Assert.IsTrue(layout.FitY, "The width preset must fit y");
        }

        /// <summary>
        /// The height preset must fit both axes with the height fit type
        /// </summary>
        [TestMethod()]
        public void Height_ShouldFitBothAxes()
        {
            // Act
            var layout = GridLayout.Height;

            // Assert
            Assert.AreEqual(GridFitTypes.Height, layout.FitType, "The height fit type must be height");
            Assert.IsTrue(layout.FitX, "The height preset must fit x");
            Assert.IsTrue(layout.FitY, "The height preset must fit y");
        }

        /// <summary>
        /// The fixed cell preset must keep the given cell size without fitting
        /// </summary>
        [TestMethod()]
        public void FixedCell_ShouldKeepGivenSize()
        {
            // Act
            var layout = GridLayout.FixedCell(new Vector2(10f, 20f));

            // Assert
            Assert.AreEqual(GridFitTypes.Uniform, layout.FitType, "The fixed cell fit type must be uniform");
            Assert.IsFalse(layout.FitX, "The fixed cell preset must not fit x");
            Assert.IsFalse(layout.FitY, "The fixed cell preset must not fit y");
            Assert.AreEqual(10f, layout.CellSize.X, Tolerance, "The cell width must be the given one");
            Assert.AreEqual(20f, layout.CellSize.Y, Tolerance, "The cell height must be the given one");
        }

        /// <summary>
        /// The fixed cell width preset must only fit the y axis
        /// </summary>
        [TestMethod()]
        public void FixedCellWidth_ShouldOnlyFitY()
        {
            // Act
            var layout = GridLayout.FixedCellWidth(10f);

            // Assert
            Assert.IsFalse(layout.FitX, "The fixed cell width preset must not fit x");
            Assert.IsTrue(layout.FitY, "The fixed cell width preset must fit y");
            Assert.AreEqual(10f, layout.CellSize.X, Tolerance, "The cell width must be the given one");
            Assert.AreEqual(0f, layout.CellSize.Y, Tolerance, "The cell height must stay zero");
        }

        /// <summary>
        /// The fixed cell height preset must only fit the x axis
        /// </summary>
        [TestMethod()]
        public void FixedCellHeight_ShouldOnlyFitX()
        {
            // Act
            var layout = GridLayout.FixedCellHeight(20f);

            // Assert
            Assert.IsTrue(layout.FitX, "The fixed cell height preset must fit x");
            Assert.IsFalse(layout.FitY, "The fixed cell height preset must not fit y");
            Assert.AreEqual(0f, layout.CellSize.X, Tolerance, "The cell width must stay zero");
            Assert.AreEqual(20f, layout.CellSize.Y, Tolerance, "The cell height must be the given one");
        }

        /// <summary>
        /// The fixed rows preset must store the row count and fit both axes
        /// </summary>
        [TestMethod()]
        public void FixedRows_ShouldStoreRowCount()
        {
            // Act
            var layout = GridLayout.FixedRows(3);

            // Assert
            Assert.AreEqual(GridFitTypes.FixedRows, layout.FitType, "The fit type must be fixed rows");
            Assert.AreEqual(3, layout.Rows, "The row count must be stored");
            Assert.IsTrue(layout.FitX, "The fixed rows preset must fit x");
            Assert.IsTrue(layout.FitY, "The fixed rows preset must fit y");
        }

        /// <summary>
        /// The fixed columns preset must store the column count and fit both axes
        /// </summary>
        [TestMethod()]
        public void FixedColumns_ShouldStoreColumnCount()
        {
            // Act
            var layout = GridLayout.FixedColumns(4);

            // Assert
            Assert.AreEqual(GridFitTypes.FixedColumns, layout.FitType, "The fit type must be fixed columns");
            Assert.AreEqual(4, layout.Columns, "The column count must be stored");
            Assert.IsTrue(layout.FitX, "The fixed columns preset must fit x");
            Assert.IsTrue(layout.FitY, "The fixed columns preset must fit y");
        }

        #endregion

        #region UpdateLayout early returns

        /// <summary>
        /// A null control list must throw
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_NullControls_ShouldThrow()
        {
            // Act and assert
            Assert.Throws<ArgumentNullException>(
                () => GridLayout.UpdateLayout(null, GridLayout.Uniform, new Vector2(100f, 100f), new Padding(0f), new Spacing(0f)));
        }

        /// <summary>
        /// An empty control list must return the parameters untouched
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_EmptyControls_ShouldReturnParameters()
        {
            // Arrange
            var parameters = GridLayout.Uniform;

            // Act
            var result = GridLayout.UpdateLayout([], parameters, new Vector2(100f, 100f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(GridFitTypes.Uniform, result.FitType, "The fit type must stay unchanged");
            Assert.AreEqual(0, result.CurrentRows, "The current rows must stay zero");
            Assert.AreEqual(0, result.CurrentColumns, "The current columns must stay zero");
        }

        /// <summary>
        /// The none fit type must return the parameters untouched
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_NoneFitType_ShouldReturnParameters()
        {
            // Arrange
            var controls = new[] { MockControl((x, y) => { }).Object };

            // Act
            var result = GridLayout.UpdateLayout(controls, GridLayout.Default, new Vector2(100f, 100f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(GridFitTypes.None, result.FitType, "The fit type must stay none");
            Assert.AreEqual(0, result.CurrentRows, "The current rows must stay zero");
        }

        #endregion

        #region UpdateLayout fit types

        /// <summary>
        /// The uniform fit type must build a square grid of equal cells
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_Uniform_ShouldBuildSquareGrid()
        {
            // Arrange
            var positions = new List<(float X, float Y)>();
            var controls = new IUIControl[4];
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i] = MockControl((x, y) => positions.Add((x, y))).Object;
            }

            // Act
            var result = GridLayout.UpdateLayout(controls, GridLayout.Uniform, new Vector2(100f, 100f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(2, result.CurrentRows, "Four controls must fit in two rows");
            Assert.AreEqual(2, result.CurrentColumns, "Four controls must fit in two columns");
            Assert.AreEqual(50f, result.CurrentCellSize.X, Tolerance, "The cell width must be half the bounds");
            Assert.AreEqual(50f, result.CurrentCellSize.Y, Tolerance, "The cell height must be half the bounds");
            Assert.HasCount(4, positions, "Every control must be positioned once");
            Assert.AreEqual(0f, positions[0].X, Tolerance, "The first control must start at x zero");
            Assert.AreEqual(0f, positions[0].Y, Tolerance, "The first control must start at y zero");
            Assert.AreEqual(50f, positions[3].X, Tolerance, "The last control must be in the second column");
            Assert.AreEqual(50f, positions[3].Y, Tolerance, "The last control must be in the second row");
            Assert.AreEqual(50f, controls[0].Width, Tolerance, "The control width must match the cell size");
            Assert.AreEqual(50f, controls[0].Height, Tolerance, "The control height must match the cell size");
        }

        /// <summary>
        /// The width fit type must derive the rows from the fixed column count
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_Width_ShouldDeriveRows()
        {
            // Arrange
            var positions = new List<(float X, float Y)>();
            var controls = new IUIControl[5];
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i] = MockControl((x, y) => positions.Add((x, y))).Object;
            }

            // Act
            var result = GridLayout.UpdateLayout(controls, GridLayout.Width, new Vector2(120f, 60f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(3, result.CurrentColumns, "Five controls must fit in three columns");
            Assert.AreEqual(2, result.CurrentRows, "Five controls in three columns must need two rows");
            Assert.AreEqual(40f, result.CurrentCellSize.X, Tolerance, "The cell width must be the bounds divided by columns");
            Assert.AreEqual(30f, result.CurrentCellSize.Y, Tolerance, "The cell height must be the bounds divided by rows");
            Assert.HasCount(5, positions, "Every control must be positioned once");
            Assert.AreEqual(40f, positions[4].X, Tolerance, "The last control must be in the second row, second column");
            Assert.AreEqual(30f, positions[4].Y, Tolerance, "The last control must be in the second row, second column");
        }

        /// <summary>
        /// The height fit type must derive the columns from the fixed row count
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_Height_ShouldDeriveColumns()
        {
            // Arrange
            var positions = new List<(float X, float Y)>();
            var controls = new IUIControl[5];
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i] = MockControl((x, y) => positions.Add((x, y))).Object;
            }

            // Act
            var result = GridLayout.UpdateLayout(controls, GridLayout.Height, new Vector2(100f, 90f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(3, result.CurrentRows, "Five controls must fit in three rows");
            Assert.AreEqual(2, result.CurrentColumns, "Five controls in three rows must need two columns");
            Assert.AreEqual(50f, result.CurrentCellSize.X, Tolerance, "The cell width must be the bounds divided by columns");
            Assert.AreEqual(30f, result.CurrentCellSize.Y, Tolerance, "The cell height must be the bounds divided by rows");
        }

        /// <summary>
        /// The fixed rows fit type must use the given rows and derive the columns
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_FixedRows_ShouldUseGivenRows()
        {
            // Arrange
            var controls = new IUIControl[5];
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i] = MockControl((x, y) => { }).Object;
            }

            // Act
            var result = GridLayout.UpdateLayout(controls, GridLayout.FixedRows(2), new Vector2(90f, 60f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(2, result.CurrentRows, "The row count must stay the given one");
            Assert.AreEqual(3, result.CurrentColumns, "Five controls in two rows must need three columns");
            Assert.AreEqual(30f, result.CurrentCellSize.X, Tolerance, "The cell width must be the bounds divided by columns");
            Assert.AreEqual(30f, result.CurrentCellSize.Y, Tolerance, "The cell height must be the bounds divided by rows");
        }

        /// <summary>
        /// The fixed columns fit type must use the given columns and derive the rows
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_FixedColumns_ShouldUseGivenColumns()
        {
            // Arrange
            var controls = new IUIControl[5];
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i] = MockControl((x, y) => { }).Object;
            }

            // Act
            var result = GridLayout.UpdateLayout(controls, GridLayout.FixedColumns(3), new Vector2(90f, 60f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(3, result.CurrentColumns, "The column count must stay the given one");
            Assert.AreEqual(2, result.CurrentRows, "Five controls in three columns must need two rows");
            Assert.AreEqual(30f, result.CurrentCellSize.X, Tolerance, "The cell width must be the bounds divided by columns");
            Assert.AreEqual(30f, result.CurrentCellSize.Y, Tolerance, "The cell height must be the bounds divided by rows");
        }

        /// <summary>
        /// A fixed cell size must be kept when the axis is not fitted
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_FixedCell_ShouldKeepCellSize()
        {
            // Arrange
            var positions = new List<(float X, float Y)>();
            var controls = new IUIControl[2];
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i] = MockControl((x, y) => positions.Add((x, y))).Object;
            }

            // Act
            var result = GridLayout.UpdateLayout(controls, GridLayout.FixedCell(new Vector2(10f, 20f)), new Vector2(100f, 100f), new Padding(0f), new Spacing(0f));

            // Assert
            Assert.AreEqual(10f, result.CurrentCellSize.X, Tolerance, "The cell width must stay the fixed one");
            Assert.AreEqual(20f, result.CurrentCellSize.Y, Tolerance, "The cell height must stay the fixed one");
            Assert.HasCount(2, positions, "Both controls must be positioned");
            Assert.AreEqual(10f, positions[1].X, Tolerance, "The second control must be one cell width to the right");
            Assert.AreEqual(0f, positions[1].Y, Tolerance, "The second control must stay in the first row");
        }

        #endregion

        #region UpdateLayout spacing and padding

        /// <summary>
        /// The spacing and padding must shrink the cells and offset the positions
        /// </summary>
        [TestMethod()]
        public void UpdateLayout_WithSpacingAndPadding_ShouldShrinkCells()
        {
            // Arrange
            var positions = new List<(float X, float Y)>();
            var controls = new IUIControl[4];
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i] = MockControl((x, y) => positions.Add((x, y))).Object;
            }

            // Act
            var result = GridLayout.UpdateLayout(
                controls,
                GridLayout.Uniform,
                new Vector2(100f, 100f),
                new Padding(5f, 5f, 5f, 5f),
                new Spacing(10f, 10f));

            // Assert
            // cellWidth = 100 / 2 - 10 / 2 * 1 - 5 / 2 - 5 / 2 = 40
            Assert.AreEqual(40f, result.CurrentCellSize.X, Tolerance, "The spacing and padding must shrink the cell width");
            Assert.AreEqual(40f, result.CurrentCellSize.Y, Tolerance, "The spacing and padding must shrink the cell height");
            Assert.AreEqual(55f, positions[1].X, Tolerance, "The second column must add one cell, one spacing and the left padding");
            Assert.AreEqual(5f, positions[0].X, Tolerance, "The first column must start at the left padding");
            Assert.AreEqual(5f, positions[0].Y, Tolerance, "The first row must start at the top padding");
        }

        #endregion
    }
}