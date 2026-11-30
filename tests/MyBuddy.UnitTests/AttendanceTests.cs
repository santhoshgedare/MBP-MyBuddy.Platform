using MyBuddy.Domain.Attendance;

namespace MyBuddy.UnitTests;

public class AttendanceTests
{
    [Fact]
    public void Create_NormalizesTimesToUtcAndTrimsNote()
    {
        var localCheckIn = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.FromHours(5));
        var localCheckOut = new DateTimeOffset(2026, 11, 30, 17, 0, 0, TimeSpan.FromHours(5));
        var record = CreateRecord(
            AttendanceStatus.Present,
            localCheckIn,
            localCheckOut,
            "  Scheduled shift  ");

        Assert.Equal(localCheckIn.ToUniversalTime(), record.CheckInAtUtc);
        Assert.Equal(localCheckOut.ToUniversalTime(), record.CheckOutAtUtc);
        Assert.Equal(TimeSpan.Zero, record.CheckInAtUtc!.Value.Offset);
        Assert.Equal("Scheduled shift", record.Note);
    }

    [Fact]
    public void Update_RejectsCheckoutBeforeCheckinWithoutChangingExistingRecord()
    {
        var checkIn = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
        var record = CreateRecord(AttendanceStatus.Present, checkIn, null, null);

        Assert.Throws<ArgumentException>(() => record.Update(
            AttendanceStatus.Present,
            checkIn,
            checkIn,
            "Correction",
            "manager-id"));

        Assert.Null(record.CheckOutAtUtc);
        Assert.Null(record.UpdatedAtUtc);
    }

    [Fact]
    public void Create_RejectsPunchTimesForNonPresentAttendance()
    {
        var checkIn = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

        Assert.Throws<ArgumentException>(() =>
            CreateRecord(AttendanceStatus.Absent, checkIn, null, null));
    }

    private static AttendanceRecord CreateRecord(
        AttendanceStatus status,
        DateTimeOffset? checkIn,
        DateTimeOffset? checkOut,
        string? note) =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 11, 30),
            status,
            checkIn,
            checkOut,
            note,
            "manager-id");
}
