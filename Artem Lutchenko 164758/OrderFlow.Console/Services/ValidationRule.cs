using OrderFlow.ConsoleApp.Models;

namespace OrderFlow.ConsoleApp.Services;

public delegate bool ValidationRule(Order order, out string errorMessage);
