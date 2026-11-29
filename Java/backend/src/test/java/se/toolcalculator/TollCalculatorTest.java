package se.toolcalculator;

import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;
import se.toolcalculator.domain.TollFeePeriodRule;

import java.time.LocalDate;
import java.time.LocalTime;
import java.time.ZoneId;
import java.util.Date;
import java.util.List;

import static org.junit.jupiter.api.Assertions.assertEquals;

class TollCalculatorTest {
    private static final List<TollFeePeriodRule> PERIODS = List.of(
            new TollFeePeriodRule(LocalTime.of(6, 0), LocalTime.of(6, 30), 8),
            new TollFeePeriodRule(LocalTime.of(6, 30), LocalTime.of(7, 0), 13),
            new TollFeePeriodRule(LocalTime.of(7, 0), LocalTime.of(8, 0), 18),
            new TollFeePeriodRule(LocalTime.of(8, 0), LocalTime.of(8, 30), 13),
            new TollFeePeriodRule(LocalTime.of(8, 30), LocalTime.of(15, 0), 8),
            new TollFeePeriodRule(LocalTime.of(15, 0), LocalTime.of(15, 30), 13),
            new TollFeePeriodRule(LocalTime.of(15, 30), LocalTime.of(17, 0), 18),
            new TollFeePeriodRule(LocalTime.of(17, 0), LocalTime.of(18, 0), 13),
            new TollFeePeriodRule(LocalTime.of(18, 0), LocalTime.of(18, 30), 8));
    private TollCalculator calculator;

    @BeforeEach
    void setUp() {
        calculator = new TollCalculator();
    }

    @ParameterizedTest
    @CsvSource({
            "6, 0, 8",
            "6, 29, 8",
            "6, 30, 13",
            "6, 59, 13",
            "7, 0, 18",
            "8, 0, 13",
            "8, 29, 13",
            "8, 30, 8",
            "9, 0, 8",
            "14, 59, 8",
            "15, 0, 13",
            "15, 29, 13",
            "15, 30, 18",
            "16, 0, 18",
            "16, 59, 18",
            "17, 0, 13",
            "17, 59, 13",
            "18, 0, 8",
            "18, 29, 8",
            "18, 30, 0",
            "5, 59, 0"
    })
    void calculatesFeeForEachTimeBand(int hour, int minute, int expectedFee) {
        assertEquals(expectedFee, fee(date(2024, 2, 6, hour, minute)));
    }

    @ParameterizedTest
    @ValueSource(strings = {
            "2024-01-01",
            "2024-04-30",
            "2024-03-29",
            "2024-03-31",
            "2024-04-01",
            "2024-05-09",
            "2024-06-21",
            "2024-11-01",
            "2026-11-06",
            "2024-07-15",
            "2024-02-03",
            "2024-02-04"
    })
    void publicHolidaysTheirEvesWeekendsAndJulyAreTollFree(String date) {
        LocalDate localDate = LocalDate.parse(date);
        assertEquals(0, fee(date(localDate, 7, 0)), date);
    }

    @Test
    void chargesRegularWeekday() {
        assertEquals(18, fee(date(2024, 2, 6, 7, 0)));
    }

    @Test
    void doesNotTreatOctoberThirtyFirstAsAnAnnualPublicHoliday() {
        assertEquals(18, fee(date(2024, 10, 31, 7, 0)));
    }

    @Test
    void tollFreeVehicleIsNotCharged() {
        assertEquals(0, calculator.getTollFee(date(2024, 2, 6, 7, 0), true, PERIODS));
    }

    @Test
    void chargesOnlyTheHighestFeeWithinOneHour() {
        assertEquals(13, dailyFee(
                date(2024, 2, 6, 6, 0),
                date(2024, 2, 6, 6, 30)));
    }

    @Test
    void includesPassExactlyOneHourAfterTheFirstInTheSameInterval() {
        assertEquals(18, dailyFee(
                date(2024, 2, 6, 6, 0),
                date(2024, 2, 6, 7, 0)));
    }

    @Test
    void startsANewIntervalWhenPassesAreMoreThanOneHourApart() {
        assertEquals(26, dailyFee(
                date(2024, 2, 6, 6, 0),
                date(2024, 2, 6, 7, 1)));
    }

    @Test
    void tollFreePassageBeforeChargingDoesNotStartAnInterval() {
        assertEquals(13, dailyFee(
                date(2024, 2, 6, 5, 30),
                date(2024, 2, 6, 6, 0),
                date(2024, 2, 6, 6, 45)));
    }

    @Test
    void tollFreePassageDoesNotRestartAnInterval() {
        Date first = date(2024, 2, 6, 6, 0);
        Date free = date(2024, 2, 6, 7, 1);
        Date second = date(2024, 2, 6, 7, 30);
        Date third = date(2024, 2, 6, 8, 15);
        assertEquals(18, calculator.getTollFee(60,
                passage -> passage.equals(free) ? 0 : passage.equals(first) ? 5 : passage.equals(second) ? 8 : 13,
                third, free, second, first));
    }

    @Test
    void returnsZeroWhenAllPassagesAreTollFree() {
        assertEquals(0, dailyFee(
                date(2024, 2, 6, 5, 0),
                date(2024, 2, 6, 5, 30)));
    }

    @Test
    void ordersPassesBeforeCalculatingIntervals() {
        assertEquals(18, dailyFee(
                date(2024, 2, 6, 7, 0),
                date(2024, 2, 6, 6, 0)));
    }

    @Test
    void capsDailyTotalAtSixtySek() {
        assertEquals(60, dailyFee(
                date(2024, 2, 6, 7, 0),
                date(2024, 2, 6, 9, 0),
                date(2024, 2, 6, 15, 30),
                date(2024, 2, 6, 16, 31)));
    }

    @Test
    void returnsZeroWhenThereAreNoPasses() {
        assertEquals(0, dailyFee());
    }

    private int fee(Date date) {
        return calculator.getTollFee(date, false, PERIODS);
    }

    private int dailyFee(Date... dates) {
        return calculator.getTollFee(60, this::fee, dates);
    }

    private static Date date(int year, int month, int day, int hour, int minute) {
        return date(LocalDate.of(year, month, day), hour, minute);
    }

    private static Date date(LocalDate date, int hour, int minute) {
        return Date.from(date.atTime(hour, minute).atZone(ZoneId.of("Europe/Stockholm")).toInstant());
    }
}
