using BuildingBlocks.Messaging.Events;
using Expenses.Api.Data;
using Expenses.Api.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Api.Consumers;

// Payroll paid these claims -> mark them Paid.
// IDEMPOTENT by design: only "Approved" claims change, so the same message twice changes nothing the second time.
public class ExpensesReimbursedConsumer(ExpensesContext db, ILogger<ExpensesReimbursedConsumer> logger) : IConsumer<ExpensesReimbursedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ExpensesReimbursedIntegrationEvent> context)
    {
        var message = context.Message;
        var updated = await db.Claims
            .Where(c => message.ClaimIds.Contains(c.Id) && c.Status == ExpenseStatus.Approved)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Status, ExpenseStatus.Paid)
                .SetProperty(c => c.PaidInPayrollRunId, message.PayrollRunId)
                .SetProperty(c => c.PaidAtUtc, DateTime.UtcNow), context.CancellationToken);

        logger.LogInformation("Payroll {Year}-{Month}: {Count} expense claims marked as paid", message.Year, message.Month, updated);
    }
}
