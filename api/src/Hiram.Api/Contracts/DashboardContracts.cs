namespace Hiram.Api.Contracts;

/// <summary>
/// The three counts the custodian checks first (F5). Overdue loans are also counted in
/// <paramref name="Out"/>, because the item is still out.
/// </summary>
public record DashboardResponse(int Available, int Out, int Overdue);
