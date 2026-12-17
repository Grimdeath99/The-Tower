namespace VerticalDistrict.Core.Simulation;

/// <summary>Provisional external funding and daily schedules. All money is in integer minor units.</summary>
public sealed record WalletTuning(
    long VisitorBudgetMinor = 12_000, long GuestBudgetMinor = 120_000,
    long WorkerAllowanceMinor = 3_000, long ResidentAllowanceMinor = 7_500,
    long HouseholdRentLimitMinor = 85_000, long CompanyRentLimitMinor = 130_000, long PurchaseLimitMinor = 3_300_000,
    int GoodsPercent = 40, int IngredientsPercent = 30,
    int WorkerLunchHour = 12, int ResidentShopHour = 19, int GuestMealHour = 8,
    int RestroomHour = 15, int RestroomSeconds = 120, int RestroomCapacity = 2, int ErrandWindowMinutes = 45)
{
    internal const long MaxBudgetMinor = 3_000_000_000L;

    internal bool IsValid() =>
        new[] { VisitorBudgetMinor, GuestBudgetMinor, WorkerAllowanceMinor, ResidentAllowanceMinor,
            HouseholdRentLimitMinor, CompanyRentLimitMinor, PurchaseLimitMinor }.All(x => x is >= 0 and <= MaxBudgetMinor)
        && GoodsPercent is >= 1 and <= 100 && IngredientsPercent is >= 1 and <= 100
        && new[] { WorkerLunchHour, ResidentShopHour, GuestMealHour, RestroomHour }.All(x => x is >= 0 and < 24)
        && RestroomSeconds is >= 1 and <= 3600 && RestroomCapacity is >= 1 and <= 200
        && ErrandWindowMinutes is >= 1 and <= 60;
}

public sealed record WalletSnapshot(WalletTuning Tuning, PersonalWallet[] Accounts);

/// <summary>Receipts refer to the treasury's authoritative ledger. A daily grant replaces unused funds.</summary>
public sealed record PersonalWallet(long PersonId, long IssuedDay, long IssuedMinor, long BalanceMinor,
    long? AdmissionQuoteMinor, long[] Receipts)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DiningNeeds? Dining { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public long SavingsMinor { get; init; }
}
