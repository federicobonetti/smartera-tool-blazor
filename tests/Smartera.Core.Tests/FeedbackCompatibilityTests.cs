using System.Reflection;
using NUnit.Framework;

// TEST-1: which missions/badges an action counts toward (FeedbackManager.IsCompatible, private).
public class FeedbackCompatibilityTests
{
    private static readonly MethodInfo IsCompatibleMethod = typeof(FeedbackManager).GetMethod(
        "IsCompatible", BindingFlags.NonPublic | BindingFlags.Static);

    private static bool IsCompatible(string type, string mode, ElementType element, ActionMode action)
    {
        return (bool)IsCompatibleMethod.Invoke(null, new object[] { type, mode, element, action });
    }

    [Test]
    public void MethodExists()
    {
        Assert.IsNotNull(IsCompatibleMethod, "FeedbackManager.IsCompatible was renamed or its signature changed");
    }

    // Exact type and mode.
    [TestCase("Instance", "Creation", ElementType.Instance, ActionMode.Creation, ExpectedResult = true)]
    [TestCase("Instance", "Creation", ElementType.Instance, ActionMode.Deletion, ExpectedResult = false)]
    [TestCase("Session", "Creation", ElementType.Instance, ActionMode.Creation, ExpectedResult = false)]
    // "None", empty or null type = any element, exact mode.
    [TestCase("None", "Creation", ElementType.Instance, ActionMode.Creation, ExpectedResult = true)]
    [TestCase("", "Creation", ElementType.Session, ActionMode.Creation, ExpectedResult = true)]
    [TestCase(null, "Creation", ElementType.Session, ActionMode.Creation, ExpectedResult = true)]
    [TestCase("None", "Creation", ElementType.Session, ActionMode.Deletion, ExpectedResult = false)]
    // "Any" type.
    [TestCase("Any", "Creation", ElementType.Session, ActionMode.Creation, ExpectedResult = true)]
    [TestCase("Any", "Creation", ElementType.Session, ActionMode.Deletion, ExpectedResult = false)]
    // "Any" mode with exact type.
    [TestCase("Instance", "Any", ElementType.Instance, ActionMode.Deletion, ExpectedResult = true)]
    [TestCase("Session", "Any", ElementType.Instance, ActionMode.Deletion, ExpectedResult = false)]
    // "Any" + "Any".
    [TestCase("Any", "Any", ElementType.Report, ActionMode.View, ExpectedResult = true)]
    // Current behavior: "None" type with "Any" mode matches nothing.
    [TestCase("None", "Any", ElementType.Instance, ActionMode.Creation, ExpectedResult = false)]
    // BADGE-6: "Superhero" (AnyMission) is never counted by element actions, only by mission recounts.
    [TestCase(FeedbackManager.AnyMissionType, "Any", ElementType.Mission, ActionMode.View, ExpectedResult = false)]
    [TestCase(FeedbackManager.AnyMissionType, "Any", ElementType.Instance, ActionMode.Creation, ExpectedResult = false)]
    // "Inclusive" (StakeholderCount) is never counted by element actions, only by stakeholder recounts.
    [TestCase(FeedbackManager.StakeholderCountType, "Creation", ElementType.Stakeholder, ActionMode.Creation, ExpectedResult = false)]
    [TestCase(FeedbackManager.StakeholderCountType, "Any", ElementType.Stakeholder, ActionMode.Creation, ExpectedResult = false)]
    public bool IsCompatible_Matrix(string type, string mode, ElementType element, ActionMode action)
    {
        return IsCompatible(type, mode, element, action);
    }

    [Test]
    public void CreatedCategoryCount_CountsIngredientsWithInstances()
    {
        Save previous = SaveManager.currentSession;
        try
        {
            SaveManager.currentSession = new Save();
            SIP sip = new SIP(new Account("tester"));
            Assert.AreEqual(0, sip.GetCreatedCategoryCount());

            sip.ingredients[0].instances.Add(new Instance());
            sip.ingredients[1].instances.Add(new Instance());
            sip.ingredients[1].instances.Add(new Instance());
            sip.ingredients.Add(null);
            sip.ingredients[2].instances = null;

            Assert.AreEqual(2, sip.GetCreatedCategoryCount());
        }
        finally
        {
            SaveManager.currentSession = previous;
        }
    }

    [Test]
    public void CompletedMissionCount_StandardOnlyOrWithCustom()
    {
        // BADGE-6: Hero counts standard missions, Superhero standard + custom.
        Save previous = SaveManager.currentSession;
        try
        {
            SaveManager.currentSession = new Save();
            SIP sip = new SIP(new Account("tester"));
            sip.activeMissions = new System.Collections.Generic.List<Mission>
            {
                new Mission { completed = true }, new Mission { completed = false }, null
            };
            sip.customMissions = null;
            Assert.AreEqual(1, sip.GetCompletedMissionCount(false));
            Assert.AreEqual(1, sip.GetCompletedMissionCount(true), "null custom list is safe");

            sip.AddCustomMission(new Mission { completed = true });
            sip.AddCustomMission(new Mission { completed = true });
            sip.AddCustomMission(new Mission { completed = false });
            Assert.AreEqual(1, sip.GetCompletedMissionCount(false));
            Assert.AreEqual(3, sip.GetCompletedMissionCount(true));
        }
        finally
        {
            SaveManager.currentSession = previous;
        }
    }

    // Progress that follows the SIP's content is recounted, never moved by clicks.
    [Test]
    public void CountedBadges_FollowTheContent()
    {
        WithSip(sip =>
        {
            sip.ingredients[0].instances.Add(new Instance());
            sip.ingredients[0].instances.Add(new Instance());
            sip.activeMissions = new System.Collections.Generic.List<Mission> { new Mission { completed = true } };
            sip.AddCustomMission(new Mission { completed = true });

            Assert.AreEqual(2, BadgeProgress(sip, "Instance", "Creation"));
            Assert.AreEqual(1, BadgeProgress(sip, "Category", "Creation"));
            Assert.AreEqual(1, BadgeProgress(sip, "Mission", "Any"), "Hero: standard missions only");
            Assert.AreEqual(2, BadgeProgress(sip, FeedbackManager.AnyMissionType, "Any"));
            Assert.IsNull(BadgeProgress(sip, "Session", "Creation"), "other badges are moved by actions");
        });
    }

    [Test]
    public void ExploredCategories_CountEachIngredientOnce()
    {
        WithSip(sip =>
        {
            Assert.AreEqual(0, sip.GetExploredCategoryCount());
            Assert.IsTrue(sip.MarkExplored(sip.ingredients[0]));
            Assert.IsFalse(sip.MarkExplored(sip.ingredients[0]), "second visit");
            Assert.AreEqual(1, sip.GetExploredCategoryCount());

            sip.ingredients[0].instances.Add(new Instance());
            sip.ingredients[1].instances.Add(new Instance());
            Assert.AreEqual(2, sip.GetExploredCategoryCount(), "ingredients with instances count as explored");

            foreach (Ingredient ing in sip.ingredients) sip.MarkExplored(ing);
            Assert.AreEqual(13, sip.GetExploredCategoryCount(), "the badge needs 13");

            sip.exploredIngredients = null;
            Assert.AreEqual(2, sip.GetExploredCategoryCount(), "a save without the list is safe");
        });
    }

    [Test]
    public void CountedMissions_CompleteFromTutorialCodesignerAndStakeholder()
    {
        WithSip(sip =>
        {
            var tutorial = new Mission { completionType = "Tutorial", completionMode = "View", completionThreshold = 0 };
            var share = new Mission { completionType = "Codesigner", completionMode = "Interaction", completionThreshold = 1 };
            var stakeholder = new Mission { completionType = "Stakeholder", completionMode = "Creation", completionThreshold = 1 };
            sip.activeMissions = new System.Collections.Generic.List<Mission> { tutorial, share, stakeholder, null };

            Assert.IsFalse(FeedbackManager.UpdateCountedMissions(sip, false));
            Assert.AreEqual(0, sip.GetCompletedMissionCount(false), "threshold 0 is not completed by itself");

            SaveManager.currentSession.userPreferences.completedTutorials.Add("splash");
            Assert.IsTrue(FeedbackManager.UpdateCountedMissions(sip, false));
            Assert.IsTrue(tutorial.IsComplete());

            sip.AddUser(new User("helper", Role.codesigner));
            sip.AddStakeholderType(new StakeholderType("School", ""));
            FeedbackManager.UpdateCountedMissions(sip, false);
            Assert.IsTrue(share.IsComplete() && stakeholder.IsComplete());

            sip.stakeholderTypes.Clear();
            Assert.IsFalse(FeedbackManager.UpdateCountedMissions(sip, false), "completed missions stay completed");
            Assert.IsTrue(stakeholder.IsComplete());
        });
    }

    private static int? BadgeProgress(SIP sip, string type, string mode)
    {
        return FeedbackManager.GetCountedProgress(sip, new Badge { completionType = type, completionMode = mode });
    }

    private static void WithSip(System.Action<SIP> test)
    {
        Save previous = SaveManager.currentSession;
        try
        {
            SaveManager.currentSession = new Save();
            test(new SIP(new Account("tester")));
        }
        finally
        {
            SaveManager.currentSession = previous;
        }
    }
}
