package se.toolcalculator.domain;

import java.time.LocalTime;

public record TollFeePeriodRule(LocalTime startTime, LocalTime stopTime, int fee) {
    public TollFeePeriodRule {
        if (startTime == null || stopTime == null || !stopTime.isAfter(startTime)) {
            throw new IllegalArgumentException("Stop time must be after start time on the same day.");
        }
        if (fee < 0) {
            throw new IllegalArgumentException("Fee cannot be negative.");
        }
    }

    public boolean includes(LocalTime time) {
        return !time.isBefore(startTime) && time.isBefore(stopTime);
    }
}
