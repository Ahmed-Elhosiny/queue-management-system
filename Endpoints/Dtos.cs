namespace QueueSystem.Endpoints;

public record IssueTicketRequest(int ServiceId);
public record CallNextRequest(int CounterId, int? ServiceId);
public record TicketActionRequest(int TicketId);
public record TransferRequest(int TicketId, int NewServiceId);

public record ServiceDto(int Id, string Name, string Prefix, bool IsActive);
public record CounterDto(int Id, string Name, bool IsActive, int[] ServiceIds);

public record TicketDto(
    int Id,
    string Code,
    int Number,
    int ServiceId,
    string ServiceName,
    int? CounterId,
    string? CounterName,
    string Status,
    int RecallCount,
    DateTime CreatedAt,
    DateTime? CalledAt);

public record DisplayCounterState(int CounterId, string CounterName, string? TicketCode, string? ServiceName, DateTime? CalledAt);
public record DisplayState(DisplayCounterState[] Counters, DisplayCounterState? LatestCall, int WaitingTotal);

public record ServiceReportRow(
    int ServiceId,
    string ServiceName,
    int Issued,
    int Completed,
    int NoShow,
    int StillWaiting,
    double? AvgWaitMinutes,
    double? AvgServiceMinutes);

public record SaveServiceRequest(string Name, string Prefix, bool IsActive);
public record SaveCounterRequest(string Name, bool IsActive, int[] ServiceIds);
