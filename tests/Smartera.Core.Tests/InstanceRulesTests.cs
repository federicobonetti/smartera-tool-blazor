// M3-4 part A: instances on their hexagon grid (InstanceRules), as Unity's InstanceView, Placement and EditInstance.
public class InstanceRulesTests
{
    private Save previousSession;
    private SIP previousSip;
    private SIP sip;
    private Ingredient ingredient;

    [SetUp]
    public void SetUp()
    {
        (previousSession, previousSip) = (SaveManager.currentSession, SaveManager.currentSIP);
        SaveManager.currentSession = new Save();
        SaveManager.currentSession.currentAccount.username = "owner";
        SaveManager.currentSIP = sip = new SIP(new Account("owner")) { id = "a" };
        ingredient = sip.GetIngredients().First(i => i.name == "equipment");
        ingredient.instances = new List<Instance>();
    }

    [TearDown]
    public void TearDown() => (SaveManager.currentSession, SaveManager.currentSIP) = (previousSession, previousSip);

    private static Instance At(float x, float y) => new Instance { id = $"{x}/{y}", pos = new Pos(x, y, -3) };

    // MOB-1: the phone list reads the grid row by row from the top, left to right; an odd column's half-row shift
    // keeps it in its row; unplaced instances come last.
    [Test]
    public void ReadingOrderGoesRowByRowFromTheTop()
    {
        Instance PlacedAt((int, int) cell, string id)
        {
            var place = InstanceRules.PlaceOf(cell);
            return new Instance { id = id, pos = new Pos(place.x, place.y, -3) };
        }
        var unplaced = new Instance { id = "unplaced" };
        var list = new List<Instance>
        {
            unplaced, PlacedAt((1, -1), "low right"), PlacedAt((1, 0), "top odd"), PlacedAt((-2, -1), "low left"),
            PlacedAt((0, 0), "top even"), null, PlacedAt((-1, 0), "top left odd")
        };
        Assert.That(InstanceRules.ReadingOrder(list).Select(i => i.id),
            Is.EqualTo(new[] { "top left odd", "top even", "top odd", "low left", "low right", "unplaced" }));
        Assert.That(InstanceRules.ReadingOrder(null), Is.Empty);
    }

    [TestCase(0f, 0f, 0, 0)]
    [TestCase(0.75f, 0.433012754f, 1, 0)]
    [TestCase(-0.75f, 0.433012754f, -1, 0)]
    [TestCase(-3f, -0.866025448f, -4, -1)]
    [TestCase(-2.25f, -0.433012754f, -3, -1)]
    [TestCase(1.5f, -1.732050896f, 2, -2)]
    public void CellsMatchUnitysSavedPositions(float x, float y, int column, int row)
    {
        Assert.That(InstanceRules.CellOf(x, y), Is.EqualTo((column, row)));
        var place = InstanceRules.PlaceOf((column, row));
        Assert.That(place.x, Is.EqualTo(x).Within(1e-4));
        Assert.That(place.y, Is.EqualTo(y).Within(1e-4));
    }

    [Test]
    public void NearbyPointsSnapToTheSameCell() =>
        Assert.That(InstanceRules.CellOf(0.78f, 0.45f), Is.EqualTo(InstanceRules.CellOf(0.75f, 0.433012754f)));

    [Test]
    public void CreateNeedsAFreeCellAndFillsUnitysFields()
    {
        var session = new Session { id = "s", sessionNumber = 3, active = true };
        sip.AddSession(session);
        Instance made = InstanceRules.Create(sip, ingredient, "Drone", "With LiDAR", (2, -1));

        Assert.That(ingredient.instances, Is.EqualTo(new[] { made }));
        Assert.That((made.name, made.description, made.sessionNumber, made.ingredientCategory, made.active), Is.EqualTo(("Drone", "With LiDAR", 3, "equipment", true)));
        Assert.That(made.id, Is.Not.Empty);
        Assert.That(made.pos.z, Is.EqualTo(-3f));
        Assert.That(InstanceRules.CellOf(made.pos.x, made.pos.y), Is.EqualTo((2, -1)));
        Assert.That(SaveManager.TryParseDate(made.creationDate, out _), Is.True);
        Assert.That(sip.GetLastActivity(), Is.Not.Null.And.Not.Empty);
        Assert.That(InstanceRules.IsFree(ingredient, made.pos.x, made.pos.y), Is.False);
    }

    [Test]
    public void AddingNeedsAnActiveSession()
    {
        Assert.That(InstanceRules.NeedsActiveSession(sip), Is.True);
        sip.AddSession(new Session { id = "s", sessionNumber = 1, active = true });
        Assert.That(InstanceRules.NeedsActiveSession(sip), Is.False);
    }

    [Test]
    public void MoveRefusesATakenCellAndAllowsItsOwn()
    {
        Instance a = At(0, 0), b = At(0.75f, 0.433012754f);
        ingredient.instances.AddRange(new[] { a, b });

        Assert.That(InstanceRules.Move(ingredient, a, (1, 0)), Is.False, "taken by b");
        Assert.That((a.pos.x, a.pos.y), Is.EqualTo((0f, 0f)));
        Assert.That(InstanceRules.Move(ingredient, a, (0, 0)), Is.True, "its own cell");
        Assert.That(InstanceRules.Move(ingredient, a, (2, -1)), Is.True);
        Assert.That(InstanceRules.CellOf(a.pos.x, a.pos.y), Is.EqualTo((2, -1)));
        Assert.That(a.pos.z, Is.EqualTo(-3f));
    }

    [Test]
    public void FirstFreeCellStartsAtTheCameraHome()
    {
        (int, int) home = InstanceRules.CellOf(0, -1);
        Assert.That(InstanceRules.FirstFreeCell(ingredient), Is.EqualTo(home));
        var place = InstanceRules.PlaceOf(home);
        ingredient.instances.Add(At(place.x, place.y));
        Assert.That(InstanceRules.FirstFreeCell(ingredient), Is.Not.EqualTo(home));
        Assert.That(InstanceRules.Occupied(ingredient).Contains(InstanceRules.FirstFreeCell(ingredient)), Is.False);
    }

    [Test]
    public void EditAndDelete()
    {
        Instance a = At(0, 0), b = At(0.75f, 0.433012754f);
        ingredient.instances.AddRange(new[] { a, b });
        InstanceRules.Edit(a, "New", "Text");
        Assert.That((a.name, a.description), Is.EqualTo(("New", "Text")));
        InstanceRules.Delete(ingredient, new Instance { id = a.id });
        Assert.That(ingredient.instances, Is.EqualTo(new[] { b }), "removed by id, as Unity");
    }

    [Test]
    public void SortLaysOutRowsOfTenInListOrder()
    {
        for (int i = 0; i < 12; i++) ingredient.instances.Add(At(5 + i, 5));
        InstanceRules.Sort(ingredient);
        var cells = ingredient.instances.Select(i => InstanceRules.CellOf(i.pos.x, i.pos.y)).ToList();
        Assert.That(cells.Take(10).Select(c => c.Item1), Is.EqualTo(Enumerable.Range(-5, 10)));
        Assert.That(cells[10].Item1, Is.EqualTo(-5));
        Assert.That(cells.Distinct().Count(), Is.EqualTo(12));
        Assert.That(ingredient.instances[0].pos.y, Is.EqualTo(-HexGrid.RowHeight / 2).Within(1e-4), "column -5 is odd: half a row up from row -1");
        Assert.That(ingredient.instances[1].pos.y, Is.EqualTo(-HexGrid.RowHeight).Within(1e-4));
        Assert.That(ingredient.instances[10].pos.y, Is.LessThan(ingredient.instances[0].pos.y), "next row below");
    }

    [Test]
    public void SavedPositionsOfTheSampleKeepTheirCells()
    {
        string folder = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../src/Smartera.Web/wwwroot/demo"));
        Save save = SaveManager.FromJson<Save>(File.ReadAllText(Path.Combine(folder, "sample-save.json")));
        int checkedCount = 0;
        foreach (Ingredient ing in save.SIPs.SelectMany(s => s.GetIngredients()))
        {
            var instances = (ing.instances ?? new List<Instance>()).Where(i => i.pos != null).ToList();
            Assert.That(InstanceRules.Occupied(ing).Count, Is.EqualTo(instances.Count), $"{ing.name}: two instances in one cell");
            foreach (Instance i in instances)
            {
                var place = InstanceRules.PlaceOf(InstanceRules.CellOf(i.pos.x, i.pos.y));
                Assert.That(place.x, Is.EqualTo(i.pos.x).Within(1e-4), i.name);
                Assert.That(place.y, Is.EqualTo(i.pos.y).Within(1e-4), i.name);
                checkedCount++;
            }
        }
        Assert.That(checkedCount, Is.GreaterThan(20));
    }

    [TestCase("en")]
    [TestCase("it")]
    [TestCase("es")]
    [TestCase("fi")]
    [TestCase("bg")]
    [TestCase("bs")]
    [TestCase("sl")]
    public void EveryIngredientHasItsCardsAndQuestionsWithPictures(string language)
    {
        string unity = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../../unity-assets/StreamingAssets"));
        List<Card> previous = LoadingManager.cards;
        try
        {
            LoadingManager.cards = LoadingManager.ParseIngredientCardTSV(File.ReadAllText(Path.Combine(unity, "Translations", $"{language}_cards.tsv")));
            foreach (Ingredient ing in sip.GetIngredients())
            {
                List<Card> cards = InstanceRules.Cards(ing);
                if (ing.name != "smartness") Assert.That(cards, Is.Not.Empty, ing.name); // smartness has questions, no cards
                foreach (Card card in cards)
                    Assert.That(File.Exists(Path.Combine(unity, "CardImages", InstanceRules.CardImage(card))), Is.True, $"{language} {InstanceRules.CardImage(card)}");
                foreach (string image in InstanceRules.QuestionImages(ing))
                    Assert.That(File.Exists(Path.Combine(unity, "RQ", language, image)), Is.True, $"{language} {image}");
            }
        }
        finally { LoadingManager.cards = previous; }
    }

    [TestCase(Role.admin, true, true, true, true)]
    [TestCase(Role.sipowner, true, true, true, true)]
    [TestCase(Role.leadcodesigner, true, true, false, true)]
    [TestCase(Role.codesigner, true, true, false, true)]
    [TestCase(Role.participant, false, false, false, false)]
    [TestCase(Role.viewer, false, false, false, false)]
    public void RightsMatchUnityAndTheSortDecision(Role role, bool create, bool move, bool editDelete, bool sort)
    {
        var s = new SIP(new Account("x")) { associatedUsers = new List<User> { new User("owner", role) } };
        Assert.That((InstanceRules.CanCreate(s), InstanceRules.CanMove(s), InstanceRules.CanEditOrDelete(s), InstanceRules.CanSort(s)),
            Is.EqualTo((create, move, editDelete, sort)));
    }

    // FIX-36: an instance moves to another session of its SIP.
    [Test]
    public void ChangeSessionMovesAnInstanceToAnotherSessionOfTheSip()
    {
        var sip = new SIP(new Account("owner"));
        var one = new Session { id = "s1", sessionNumber = 1 };
        Assert.That(InstanceRules.CanChangeSession(sip), Is.False);
        sip.AddSession(one);
        Assert.That(InstanceRules.CanChangeSession(sip), Is.False);
        var two = new Session { id = "s2", sessionNumber = 2 };
        sip.AddSession(two);
        Assert.That(InstanceRules.CanChangeSession(sip), Is.True);

        var instance = new Instance { name = "x", sessionNumber = 1 };
        Assert.That(InstanceRules.ChangeSession(sip, instance, two), Is.True);
        Assert.That(instance.sessionNumber, Is.EqualTo(2));
        Assert.That(InstanceRules.ChangeSession(sip, instance, new Session { id = "other", sessionNumber = 9 }), Is.False);
        Assert.That(instance.sessionNumber, Is.EqualTo(2));
    }
}
