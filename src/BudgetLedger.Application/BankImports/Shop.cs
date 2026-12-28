using System.Text;

namespace BudgetLedger.Application.BankImports;

/// <summary>
/// Which shop a bank's description is about, and what it probably sells. The list is part of the app, because asking
/// a service on the internet would send people's transactions away.
/// </summary>
/// <param name="Name">The same for every branch and visit, in capitals.</param>
/// <param name="Category">What it was probably for.</param>
internal sealed record Shop(string Name, Category Category)
{
    public static readonly Category NotSorted = new("Not sorted yet", "Other", [], []);

    private static readonly Category Transfers = new("Transfers", "Other", [], ["TRANSFER", "TFR", "OSKO", "PAYID"]);

    /// <summary>In this order, because the first one with a matching word wins. A transfer to a person called Stan isn't a subscription.</summary>
    public static readonly IReadOnlyList<Category> Categories =
    [
        Transfers,
        new("Groceries", "Day to day", ["WOOLWORTHS", "COLES", "ALDI", "IGA", "COSTCO", "HARRIS FARM", "FOODWORKS", "DRAKES", "FOODLAND"], ["SUPERMARKET", "GROCER", "GROCERS", "BUTCHER", "BUTCHERS", "FRUIT"]),
        new(
            "Eating out",
            "Day to day",
            ["UBER EATS", "DOORDASH", "MENULOG", "MCDONALDS", "KFC", "HUNGRY JACKS", "DOMINOS", "SUBWAY", "GUZMAN Y GOMEZ", "NANDOS", "GRILLD", "STARBUCKS", "GLORIA JEANS", "BOOST JUICE", "RED ROOSTER", "OPORTO", "ZAMBRERO", "SUSHI HUB"],
            ["CAFE", "COFFEE", "ESPRESSO", "RESTAURANT", "BAKERY", "BAKEHOUSE", "PIZZA", "SUSHI", "KEBAB", "KEBABS", "BURGER", "BURGERS", "NOODLE", "NOODLES", "THAI", "BISTRO", "PUB", "HOTEL", "BAR"]),
        new(
            "Transport",
            "Day to day",
            ["MYKI", "OPAL", "TRANSPORTFORNSW", "TRANSLINK", "METROCARD", "UBER", "DIDI", "OLA", "13CABS", "COLES EXPRESS", "REDDY EXPRESS", "BP", "SHELL", "AMPOL", "CALTEX", "7 ELEVEN", "UNITED PETROLEUM", "LIBERTY OIL", "MOBIL", "METRO PETROLEUM", "LINKT", "EASTLINK", "WILSON PARKING", "SECURE PARKING", "EASYPARK", "CELLOPARK", "VICROADS", "SERVICE NSW"],
            ["PETROL", "PETROLEUM", "FUEL", "PARKING", "TAXI", "CABS", "TOLL", "TOLLS"]),
        new(
            "Shopping",
            "Day to day",
            ["KMART", "TARGET", "BIG W", "BUNNINGS", "OFFICEWORKS", "JB HI FI", "HARVEY NORMAN", "THE GOOD GUYS", "IKEA", "MYER", "DAVID JONES", "AMAZON", "EBAY", "TEMU", "SHEIN", "UNIQLO", "COTTON ON", "REBEL", "ANACONDA", "BCF", "SPOTLIGHT", "THE REJECT SHOP", "DAISO", "DYMOCKS", "MECCA", "SEPHORA", "THE ICONIC", "CATCH COM AU"],
            []),
        new("Health", "Day to day", ["CHEMIST WAREHOUSE", "PRICELINE", "TERRYWHITE CHEMMART", "SPECSAVERS"], ["CHEMIST", "PHARMACY", "MEDICAL", "DENTAL", "DENTIST", "DOCTOR", "PHYSIO", "PHYSIOTHERAPY", "PATHOLOGY", "HOSPITAL", "OPTOMETRIST"]),
        new(
            "Fun and subscriptions",
            "Day to day",
            ["NETFLIX", "SPOTIFY", "STAN", "DISNEY PLUS", "BINGE", "KAYO", "YOUTUBE", "APPLE COM BILL", "GOOGLE PLAY", "AUDIBLE", "STEAM", "STEAMGAMES", "PLAYSTATION", "NINTENDO", "XBOX", "HOYTS", "VILLAGE CINEMAS", "EVENT CINEMAS", "TICKETEK", "TICKETMASTER", "DAN MURPHYS", "BWS", "LIQUORLAND"],
            ["CINEMA", "CINEMAS", "GYM", "FITNESS", "LIQUOR", "MUSEUM", "ZOO"]),
        new("Rent or mortgage", "Home", [], ["RENT", "RENTAL", "MORTGAGE", "REAL ESTATE", "HOME LOAN", "STRATA"]),
        new(
            "Power, gas and water",
            "Home",
            ["AGL", "ORIGIN ENERGY", "ENERGYAUSTRALIA", "ENERGY AUSTRALIA", "RED ENERGY", "ALINTA ENERGY", "MOMENTUM ENERGY", "POWERSHOP", "YARRA VALLEY WATER", "SOUTH EAST WATER", "SYDNEY WATER"],
            ["ELECTRICITY", "ENERGY", "GAS", "WATER"]),
        new("Phone and internet", "Home", ["TELSTRA", "OPTUS", "VODAFONE", "TPG", "IINET", "AUSSIE BROADBAND", "BELONG", "BOOST MOBILE", "AMAYSIM", "FELIX MOBILE", "SUPERLOOP"], ["INTERNET", "BROADBAND", "TELECOM"]),
        new("Insurance", "Home", ["AAMI", "NRMA", "RACV", "RACQ", "BUDGET DIRECT", "ALLIANZ", "SUNCORP INSURANCE", "YOUI", "MEDIBANK", "BUPA", "HCF", "NIB", "AHM"], ["INSURANCE"]),
        new("Cash", "Other", [], ["ATM", "CASH"]),
        new("Bank fees", "Other", [], ["FEE", "FEES", "INTEREST"]),
    ];

    /// <summary>With the longest first, so that Uber Eats isn't taken for Uber.</summary>
    private static readonly (string Name, Category Category)[] Chains =
        [.. Categories.SelectMany(category => category.Chains.Select(chain => (chain, category))).OrderByDescending(each => each.chain.Length)];

    /// <summary>What banks write before a shop's name.</summary>
    private static readonly HashSet<string> Openers = new(
        ["WITHDRAWAL", "ONLINE", "MOBILE", "BANKING", "ANZ", "PYMT", "VISA", "MASTERCARD", "DEBIT", "CREDIT", "CARD", "PURCHASE", "EFTPOS", "POS", "DIRECT", "PAYMENT", "TO", "BY", "AUTHORITY", "SQ", "PAYPAL", "XX", "INTERNET", "BPAY"],
        StringComparer.Ordinal);

    public static Shop Of(string description)
    {
        // ANZ's own words for its website, which would look like an internet bill.
        var text = Plain(description).Replace("INTERNET BANKING", "BANKING", StringComparison.Ordinal);
        var isToAPerson = IsToAPerson(text);
        var chain = Chains.FirstOrDefault(each => !isToAPerson && Has(text, each.Name));

        return chain.Name is null
            ? new Shop(isToAPerson ? WithoutReceipt(text) : NameIn(text), Categories.FirstOrDefault(category => category.Words.Any(word => Has(text, word))) ?? NotSorted)
            : new Shop(chain.Name, chain.Category);
    }

    /// <summary>
    /// Whether this is a transfer, or how Westpac, ANZ or NAB writes a payment to somebody, who can also be called Stan or
    /// Coles. The bank's words stay in the name, so that nobody shares one with a shop.
    /// </summary>
    /// <param name="text">The plain description.</param>
    private static bool IsToAPerson(string text) =>
        Transfers.Words.Append("PYMT").Append("BANKING PAYMENT").Any(word => Has(text, word))
        || (text.Split(' ') is ["ONLINE", var receipt, ..] && IsNumber(receipt));

    /// <summary>Keeps what tells two people or billers apart, such as XX1234 or the number of a phone, an account or a biller.</summary>
    /// <param name="text">The plain description.</param>
    private static string WithoutReceipt(string text)
    {
        const int ShortestReceipt = 6;
        var words = text.Split(' ');

        var kept = words.Where((word, index) =>
            (index > 0 && words[index - 1] is "TO" or "PAYID" or "BPAY")
            || (!word.All(char.IsDigit) && word.Count(char.IsDigit) < ShortestReceipt));

        return string.Join(' ', kept) is { Length: > 0 } found ? found : text;
    }

    /// <summary>The words between what banks write first and the first number, which is a branch, a card or a date.</summary>
    /// <param name="text">The plain description.</param>
    private static string NameIn(string text)
    {
        var name = text.Split(' ')
            .SkipWhile(word => Openers.Contains(word) || IsNumber(word))
            .TakeWhile(word => !IsNumber(word));

        return string.Join(' ', name) is { Length: > 0 } found ? found : WithoutReceipt(text);
    }

    /// <summary>Whether a word is a number or a code such as V4321 or XX1234.</summary>
    /// <param name="word">The word.</param>
    private static bool IsNumber(string word) => word.Any(char.IsDigit) && word.Count(char.IsLetter) < 3;

    private static bool Has(string text, string words) => $" {text} ".Contains($" {words} ", StringComparison.Ordinal);

    /// <summary>Capitals and digits with single spaces, so that Domino's, DOMINOS and "Domino’s *123" look alike.</summary>
    /// <param name="description">What the bank wrote.</param>
    private static string Plain(string description)
    {
        var plain = new StringBuilder();

        foreach (var letter in description.Where(letter => letter is not ('\'' or '’')))
        {
            if (char.IsLetterOrDigit(letter))
            {
                plain.Append(char.ToUpperInvariant(letter));
            }
            else if (plain is [.., not ' '])
            {
                plain.Append(' ');
            }
        }

        return plain.ToString().TrimEnd() is { Length: > 0 } words ? words : "NO DESCRIPTION";
    }
}
