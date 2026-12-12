using Engine;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics.CodeAnalysis;

namespace EngineTests
{
    /// <summary>
    /// Tests for the double-check performed inside the mutation lock of SceneComponentCollection
    /// </summary>
    /// <remarks>
    /// The membership check performed before acquiring the lock is not atomic with respect to the
    /// mutation itself: another thread can remove the component in the meantime. The locked
    /// recheck must detect that case and skip the mutation, keeping the collection consistent
    /// </remarks>
    [ExcludeFromCodeCoverage]
    [TestClass()]
    [OSCondition(OperatingSystems.Windows)]
    public class SceneComponentCollectionRecheckTests
    {
        /// <summary>
        /// A component that disappears between the pre-lock check and the locked recheck must not
        /// be removed again (the recheck must short-circuit the mutation)
        /// </summary>
        [TestMethod()]
        public void RemoveComponent_WhenRemovedBetweenChecks_ShouldShortCircuitLockedMutation()
        {
            var components = new SceneComponentCollection();

            //Scripted presence: present at the pre-lock check, gone at the locked recheck
            var component = new RaceSceneObject("RaceComponent", [true, false]);

            components.AddComponent(component, SceneObjectUsages.Object, 0);

            Assert.AreEqual(1, components.Count);

            //A distinct instance takes part in the removal comparison, so the stored component's
            //scripted answers drive the membership checks
            var removalTwin = new RaceSceneObject("RaceComponent", []);

            bool callbackInvoked = false;
            components.RemoveComponent(removalTwin, _ => callbackInvoked = true);

            Assert.AreEqual(1, components.Count, "The locked recheck must skip the removal of an already-removed component");
            Assert.IsTrue(callbackInvoked, "The removal callback must be invoked even when the recheck short-circuits");
        }

        /// <summary>
        /// A component whose pre-lock check finds it absent must not reach the locked mutation
        /// </summary>
        [TestMethod()]
        public void RemoveComponent_WhenNotPresent_ShouldNotMutate()
        {
            var components = new SceneComponentCollection();

            var component = new RaceSceneObject("UnknownComponent", [false]);

            components.RemoveComponent(component);

            Assert.AreEqual(0, components.Count);
        }
    }

    /// <summary>
    /// Scene object whose Equals answer is scripted to simulate a membership change
    /// happening between the pre-lock check and the locked recheck
    /// </summary>
    class RaceSceneObject(string id, bool[] equalsScript) : ISceneObject
    {
        int equalsCall = 0;

        public string Id { get; } = id;
        public string Name { get; set; } = id;
        public bool Active { get; set; } = true;
        public Scene Scene => null;
        public SceneObjectUsages Usage { get; set; }
        public int Layer { get; set; }
        public bool HasOwner => false;
        public ISceneObject Owner { get; set; }

        public override bool Equals(object obj)
        {
            //Each membership comparison consumes the next scripted answer
            bool answer = equalsCall < equalsScript.Length && equalsScript[equalsCall];
            equalsCall++;

            return answer;
        }

        public override int GetHashCode() => Id?.GetHashCode() ?? 0;
    }
}