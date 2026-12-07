using System.Text.RegularExpressions;
using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Enums;
using FoodOrdering.Domain.Store;

namespace FoodOrdering.Infrastructure.Persistence.Seed;

/// <summary>Starter Indian menu for Jyothi Kitchen. Prices are SGD, GST inclusive. Editable later via admin.</summary>
internal static partial class MenuSeedData
{
    internal sealed record Catalogue(
        IReadOnlyList<Category> Categories,
        IReadOnlyList<OptionGroup> OptionGroups,
        IReadOnlyList<Deal> Deals);

    public static Catalogue BuildCatalogue()
    {
        // ---------------- Option groups ----------------
        var spice = Group("Spice Level", SelectionType.Single, 1, 1, "How hot would you like it?",
            ("Mild", 0m, false), ("Medium", 0m, true), ("Hot", 0m, false), ("Extra Hot", 0m, false));
        var portion = Group("Portion Size", SelectionType.Single, 1, 1, null,
            ("Regular", 0m, true), ("Large", 4.00m, false));
        var addRiceOrBread = Group("Add Rice or Bread", SelectionType.Multiple, 0, 3, "Make it a meal",
            ("Steamed Basmati Rice", 3.00m, false), ("Jeera Rice", 4.00m, false),
            ("Butter Naan", 3.00m, false), ("Garlic Naan", 3.50m, false));
        var biryaniExtras = Group("Biryani Extras", SelectionType.Multiple, 0, 3, null,
            ("Extra Raita", 1.50m, false), ("Boiled Egg", 1.20m, false), ("Mirchi ka Salan", 2.50m, false));
        var dosaExtras = Group("Dosa Extras", SelectionType.Multiple, 0, 4, null,
            ("Extra Sambar", 1.00m, false), ("Extra Coconut Chutney", 0.80m, false),
            ("Cheese", 1.50m, false), ("Ghee Roast", 1.50m, false));
        var lassiSize = Group("Lassi Size", SelectionType.Single, 1, 1, null,
            ("Regular", 0m, true), ("Large", 1.50m, false));
        var ice = Group("Ice", SelectionType.Single, 1, 1, null,
            ("Normal Ice", 0m, true), ("Less Ice", 0m, false), ("No Ice", 0m, false));
        var softDrink = Group("Choose Your Drink", SelectionType.Single, 1, 1, null,
            ("Cola", 0m, true), ("Zero Sugar Cola", 0m, false), ("Lemon-Lime Soda", 0m, false), ("Isotonic Drink", 0m, false));

        var groups = new List<OptionGroup> { spice, portion, addRiceOrBread, biryaniExtras, dosaExtras, lassiSize, ice, softDrink };

        // ---------------- Categories & items ----------------
        var categories = new List<Category>();
        Category Cat(string name, string description)
        {
            var c = new Category { Name = name, Slug = Slugify(name), Description = description, DisplayOrder = categories.Count + 1 };
            categories.Add(c);
            return c;
        }

        var starters = Cat("Starters", "Crispy, tangy bites to begin your meal.");
        var tandoor = Cat("Tandoori & Grills", "Marinated overnight and charred in our clay oven.");
        var meatCurries = Cat("Meat & Seafood Curries", "Slow-cooked gravies from across India.");
        var vegCurries = Cat("Vegetarian Curries", "Hearty paneer, lentil and vegetable classics.");
        var biryani = Cat("Biryani & Rice", "Fragrant basmati, layered and dum-cooked.");
        var southIndian = Cat("Dosa & South Indian", "Crisp dosas and soft idlis with sambar and chutney.");
        var breads = Cat("Breads", "Fresh from the tandoor.");
        var desserts = Cat("Desserts", "Something sweet to finish.");
        var drinks = Cat("Drinks", "Lassis, chai and coolers.");

        MenuItem Item(Category cat, string name, decimal price, string description,
            SpiceLevel spiceLevel = SpiceLevel.None, bool veg = false, bool vegan = false,
            bool featured = false, params OptionGroup[] options)
        {
            var item = new MenuItem
            {
                Category = cat, Name = name, Slug = Slugify(name), Description = description, Price = price,
                SpiceLevel = spiceLevel, IsVegetarian = veg || vegan, IsVegan = vegan, IsFeatured = featured,
                DisplayOrder = cat.MenuItems.Count + 1,
            };
            for (var i = 0; i < options.Length; i++)
                item.OptionGroups.Add(new MenuItemOptionGroup { MenuItem = item, OptionGroup = options[i], DisplayOrder = i + 1 });
            cat.MenuItems.Add(item);
            return item;
        }

        var curryOptions = new[] { spice, portion, addRiceOrBread };

        // Starters
        Item(starters, "Vegetable Samosa (2 pcs)", 5.90m, "Flaky pastry filled with spiced potato and peas, with tamarind chutney.", SpiceLevel.Mild, vegan: true);
        Item(starters, "Onion Bhaji", 6.50m, "Crispy gram-flour onion fritters with mint chutney.", SpiceLevel.Mild, vegan: true);
        Item(starters, "Pani Puri (6 pcs)", 6.90m, "Hollow crisp puris with spiced potato and tangy mint water.", SpiceLevel.Medium, vegan: true);
        Item(starters, "Gobi Manchurian", 8.90m, "Indo-Chinese crispy cauliflower tossed in a spicy garlic sauce.", SpiceLevel.Medium, veg: true, options: spice);
        Item(starters, "Chicken 65", 9.90m, "Fiery deep-fried chicken with curry leaves and red chilli.", SpiceLevel.Hot, featured: true, options: spice);

        // Tandoori & Grills
        Item(tandoor, "Tandoori Chicken (Half)", 14.90m, "Bone-in chicken in yoghurt and Kashmiri chilli marinade.", SpiceLevel.Medium, featured: true, options: spice);
        Item(tandoor, "Chicken Tikka", 13.90m, "Boneless chicken pieces grilled with peppers and onions.", SpiceLevel.Medium, options: spice);
        Item(tandoor, "Paneer Tikka", 12.90m, "Cottage cheese cubes marinated in spiced yoghurt and grilled.", SpiceLevel.Medium, veg: true, options: spice);
        Item(tandoor, "Lamb Seekh Kebab", 15.90m, "Minced lamb skewers with ginger, garlic and fresh herbs.", SpiceLevel.Medium, options: spice);
        Item(tandoor, "Tandoori Prawns", 18.90m, "Tiger prawns in ajwain and lemon marinade.", SpiceLevel.Medium, options: spice);

        // Meat & Seafood Curries
        var butterChicken = Item(meatCurries, "Butter Chicken", 14.90m, "Tandoor-grilled chicken in a silky tomato, butter and cream gravy.", SpiceLevel.Mild, featured: true, options: curryOptions);
        var tikkaMasala = Item(meatCurries, "Chicken Tikka Masala", 14.90m, "Chargrilled chicken tikka in a rich onion-tomato masala.", SpiceLevel.Medium, options: curryOptions);
        var chettinad = Item(meatCurries, "Chettinad Chicken", 15.50m, "Tamil Nadu-style curry with roasted black pepper and coconut.", SpiceLevel.Hot, options: curryOptions);
        var roganJosh = Item(meatCurries, "Lamb Rogan Josh", 17.90m, "Kashmiri slow-braised lamb with aromatic spices.", SpiceLevel.Medium, options: curryOptions);
        var vindaloo = Item(meatCurries, "Mutton Vindaloo", 17.90m, "Goan-style tangy, fiery curry with vinegar and chillies.", SpiceLevel.Hot, options: curryOptions);
        var fishCurry = Item(meatCurries, "Goan Fish Curry", 16.90m, "Fish simmered in coconut milk, kokum and red chilli.", SpiceLevel.Hot, options: curryOptions);

        // Vegetarian Curries
        var paneerButter = Item(vegCurries, "Paneer Butter Masala", 12.90m, "Paneer cubes in a creamy tomato and cashew gravy.", SpiceLevel.Mild, veg: true, featured: true, options: curryOptions);
        var palakPaneer = Item(vegCurries, "Palak Paneer", 12.90m, "Paneer in a smooth, lightly spiced spinach purée.", SpiceLevel.Mild, veg: true, options: curryOptions);
        var dalMakhani = Item(vegCurries, "Dal Makhani", 10.90m, "Black lentils slow-cooked overnight with butter and cream.", SpiceLevel.Mild, veg: true, options: curryOptions);
        var chana = Item(vegCurries, "Chana Masala", 10.50m, "Chickpeas in a tangy Punjabi onion-tomato masala.", SpiceLevel.Medium, vegan: true, options: curryOptions);
        var alooGobi = Item(vegCurries, "Aloo Gobi", 10.50m, "Potato and cauliflower dry curry with turmeric and cumin.", SpiceLevel.Medium, vegan: true, options: curryOptions);

        // Biryani & Rice
        var chickenBiryani = Item(biryani, "Hyderabadi Chicken Dum Biryani", 15.90m, "Basmati and marinated chicken sealed and dum-cooked, served with raita.", SpiceLevel.Medium, featured: true, options: [spice, biryaniExtras]);
        var muttonBiryani = Item(biryani, "Mutton Biryani", 18.90m, "Tender mutton layered with saffron basmati, served with raita.", SpiceLevel.Medium, options: [spice, biryaniExtras]);
        var vegBiryani = Item(biryani, "Vegetable Biryani", 12.90m, "Seasonal vegetables and basmati with whole spices, served with raita.", SpiceLevel.Medium, veg: true, options: [spice, biryaniExtras]);
        var basmati = Item(biryani, "Steamed Basmati Rice", 3.50m, "Fluffy long-grain basmati.", vegan: true);
        var jeeraRice = Item(biryani, "Jeera Rice", 4.50m, "Basmati tempered with cumin and ghee.", veg: true);

        // Dosa & South Indian
        var plainDosa = Item(southIndian, "Plain Dosa", 6.90m, "Crisp fermented rice-lentil crêpe with sambar and chutneys.", vegan: true, options: dosaExtras);
        var masalaDosa = Item(southIndian, "Masala Dosa", 8.90m, "Crisp dosa filled with spiced potato masala.", SpiceLevel.Mild, veg: true, featured: true, options: dosaExtras);
        var mysoreDosa = Item(southIndian, "Mysore Masala Dosa", 9.90m, "Dosa spread with red chilli-garlic chutney and potato masala.", SpiceLevel.Medium, veg: true, options: dosaExtras);
        var idli = Item(southIndian, "Idli (3 pcs)", 6.90m, "Steamed rice cakes with sambar and coconut chutney.", vegan: true);
        var vada = Item(southIndian, "Medu Vada (2 pcs)", 6.50m, "Crispy lentil doughnuts with sambar and chutney.", SpiceLevel.Mild, vegan: true);

        // Breads
        var plainNaan = Item(breads, "Plain Naan", 3.00m, "Soft leavened bread from the tandoor.", veg: true);
        var butterNaan = Item(breads, "Butter Naan", 3.50m, "Naan brushed with butter.", veg: true);
        var garlicNaan = Item(breads, "Garlic Naan", 4.00m, "Naan topped with garlic and coriander.", veg: true);
        var cheeseNaan = Item(breads, "Cheese Naan", 5.50m, "Naan stuffed with melted cheese.", veg: true);
        var roti = Item(breads, "Tandoori Roti", 2.50m, "Whole-wheat flatbread.", vegan: true);
        var paratha = Item(breads, "Laccha Paratha", 4.50m, "Flaky, layered whole-wheat paratha.", veg: true);

        // Desserts
        var gulabJamun = Item(desserts, "Gulab Jamun (2 pcs)", 4.90m, "Warm milk dumplings in cardamom syrup.", veg: true);
        var rasmalai = Item(desserts, "Rasmalai (2 pcs)", 5.90m, "Soft cheese patties in saffron-pistachio milk.", veg: true);
        var kulfi = Item(desserts, "Mango Kulfi", 5.50m, "Traditional Indian ice cream with Alphonso mango.", veg: true);
        var halwa = Item(desserts, "Gajar Halwa", 5.90m, "Slow-cooked carrot pudding with ghee and nuts.", veg: true);

        // Drinks
        var mangoLassi = Item(drinks, "Mango Lassi", 5.50m, "Chilled yoghurt smoothie with Alphonso mango.", veg: true, featured: true, options: [lassiSize, ice]);
        var sweetLassi = Item(drinks, "Sweet Lassi", 4.90m, "Classic chilled sweetened yoghurt drink.", veg: true, options: [lassiSize, ice]);
        var chai = Item(drinks, "Masala Chai", 3.50m, "Spiced milk tea with ginger and cardamom.", veg: true);
        var limeSoda = Item(drinks, "Fresh Lime Soda", 4.50m, "Sweet, salted or mixed — refreshingly tangy.", vegan: true, options: ice);
        var can = Item(drinks, "Soft Drink (Can)", 2.50m, "330 ml can.", vegan: true, options: softDrink);
        Item(drinks, "Mineral Water", 1.80m, "500 ml bottle.", vegan: true);

        // ---------------- Deals ----------------
        MenuItem[] allCurries = [butterChicken, tikkaMasala, chettinad, roganJosh, vindaloo, fishCurry, paneerButter, palakPaneer, dalMakhani, chana, alooGobi];
        MenuItem[] biryanis = [chickenBiryani, muttonBiryani, vegBiryani];
        MenuItem[] naanAndRoti = [plainNaan, butterNaan, garlicNaan, cheeseNaan, roti, paratha];
        MenuItem[] riceOrBread = [basmati, jeeraRice, plainNaan, butterNaan, garlicNaan];
        MenuItem[] everydayDrinks = [sweetLassi, chai, limeSoda, can];
        MenuItem[] premiumDrinks = [mangoLassi, sweetLassi, chai, limeSoda, can];
        MenuItem[] starterChoices = categories.Single(c => c == starters).MenuItems.ToArray();

        var deals = new List<Deal>();
        Deal NewDeal(string name, decimal price, string description, params (string Slot, int Qty, MenuItem[] Items)[] slots)
        {
            var deal = new Deal { Name = name, Slug = Slugify(name), Price = price, Description = description, DisplayOrder = deals.Count + 1 };
            for (var i = 0; i < slots.Length; i++)
            {
                deal.Slots.Add(new DealSlot
                {
                    Deal = deal, Name = slots[i].Slot, Quantity = slots[i].Qty, DisplayOrder = i + 1,
                    EligibleItems = slots[i].Items.ToList(),
                });
            }
            deals.Add(deal);
            return deal;
        }

        NewDeal("Solo Feast", 14.90m, "Any curry with rice or naan and a drink — lunch sorted.",
            ("Choose your curry", 1, allCurries),
            ("Choose rice or bread", 1, riceOrBread),
            ("Choose a drink", 1, everydayDrinks));
        NewDeal("Curry Night for Two", 39.90m, "Two curries, a biryani, two breads and two drinks.",
            ("Choose 2 curries", 2, allCurries),
            ("Choose a biryani", 1, biryanis),
            ("Choose 2 breads", 2, naanAndRoti),
            ("Choose 2 drinks", 2, premiumDrinks));
        NewDeal("Family Feast", 79.90m, "Feeds 4–5: starters, curries, biryanis, breads and dessert.",
            ("Choose 2 starters", 2, starterChoices),
            ("Choose 3 curries", 3, allCurries),
            ("Choose 2 biryanis", 2, biryanis),
            ("Choose 4 breads", 4, naanAndRoti),
            ("Choose 2 desserts", 2, [gulabJamun, rasmalai, kulfi, halwa]));
        NewDeal("South Indian Tiffin", 12.90m, "A dosa, a side and a hot masala chai.",
            ("Choose a dosa", 1, [plainDosa, masalaDosa, mysoreDosa]),
            ("Choose a side", 1, [idli, vada]),
            ("Your drink", 1, [chai]));

        return new Catalogue(categories, groups, deals);
    }

    /// <summary>Default outlet settings. Contact details are placeholders to update in the admin panel.</summary>
    public static StoreSettings BuildStoreSettings() => new()
    {
        StoreName = "Jyothi Kitchen",
        PhoneNumber = "+6560000000",
        Email = "orders@jyothikitchen.example",
        AddressLine = "Update outlet address in admin settings",
        PostalCode = "000000",
        GstRate = 0.09m,
        DeliveryFee = 5.00m,
        FreeDeliveryThreshold = 60.00m,
        MinimumDeliveryOrder = 20.00m,
        PickupPrepMinutes = 20,
        DeliveryEstimateMinutes = 45,
        IsAcceptingOrders = true,
        OpeningHours = Enum.GetValues<DayOfWeek>()
            .Select(d => new OpeningHours { DayOfWeek = d, OpensAt = new TimeOnly(11, 0), ClosesAt = new TimeOnly(22, 0) })
            .ToList(),
    };

    private static OptionGroup Group(string name, SelectionType type, int min, int max, string? description,
        params (string Name, decimal Price, bool IsDefault)[] choices) => new()
    {
        Name = name,
        Description = description,
        SelectionType = type,
        MinSelections = min,
        MaxSelections = max,
        Choices = choices.Select((c, i) => new OptionChoice
        {
            Name = c.Name, PriceAdjustment = c.Price, IsDefault = c.IsDefault, DisplayOrder = i + 1,
        }).ToList(),
    };

    internal static string Slugify(string value)
    {
        var slug = NonSlugChars().Replace(value.ToLowerInvariant(), "-");
        return slug.Trim('-');
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugChars();
}
