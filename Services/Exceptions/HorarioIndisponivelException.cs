namespace MinhaApi.Services.Exceptions;

/// <summary>O profissional já tem um agendamento que ocupa o horário pedido.</summary>
public class HorarioIndisponivelException : Exception
{
    public HorarioIndisponivelException(string message) : base(message) { }
}
