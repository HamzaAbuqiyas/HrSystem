using HrSystem.Tests.Common;

namespace Expenses.IntegrationTests;

public class ExpensesFactory() : PostgresApiFactory<Program>("ExpensesDb");
