package se.toolcalculator;

import java.time.DayOfWeek;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.MonthDay;
import java.time.ZoneId;
import java.util.Arrays;
import java.util.Date;
import java.util.List;
import java.util.Set;
import java.util.function.ToIntFunction;

import se.toolcalculator.domain.TollFeePeriodRule;

import static java.time.DayOfWeek.SATURDAY;
import static java.time.DayOfWeek.SUNDAY;
import static java.time.Month.DECEMBER;
import static java.time.Month.JANUARY;
import static java.time.Month.JULY;
import static java.time.Month.JUNE;
import static java.time.Month.MAY;
import static java.time.Month.NOVEMBER;
import static java.util.concurrent.TimeUnit.HOURS;

public class TollCalculator {
    private static final ZoneId SWEDISH_TIME_ZONE = ZoneId.of("Europe/Stockholm");
    private static final Set<MonthDay> FIXED_PUBLIC_HOLIDAYS = Set.of(MonthDay.of(JANUARY, 1), MonthDay.of(JANUARY, 6), MonthDay.of(MAY, 1), MonthDay.of(JUNE, 6), MonthDay.of(DECEMBER, 25), MonthDay.of(DECEMBER, 26));
    public int getTollFee(int maxDailyFee, ToIntFunction<Date> feeForPassage, Date... dates) {
        if (dates.length == 0) return 0;

        Date[] sortedDates = Arrays.copyOf(dates, dates.length);
        Arrays.sort(sortedDates);

        int totalFee = 0;
        Date intervalStart = null;
        int intervalFee = 0;

        for (Date date : sortedDates) {
            int fee = feeForPassage.applyAsInt(date);
            if (fee == 0) continue;

            if (intervalStart == null || date.getTime() - intervalStart.getTime() > HOURS.toMillis(1)) {
                totalFee += intervalFee;
                intervalStart = date;
                intervalFee = 0;
            }
            intervalFee = Math.max(intervalFee, fee);
        }

        return Math.min(totalFee + intervalFee, maxDailyFee);
    }

    public int getTollFee(final Date date, boolean tollFree, List<TollFeePeriodRule> feePeriods) {
        if (isTollFreeDate(date) || tollFree) return 0;
        LocalTime time = date.toInstant().atZone(SWEDISH_TIME_ZONE).toLocalTime();

        return feePeriods.stream()
                .filter(period -> period.includes(time))
                .mapToInt(TollFeePeriodRule::fee)
                .findFirst()
                .orElse(0);
    }

    private boolean isTollFreeDate(Date date) {
        LocalDate localDate = date.toInstant().atZone(SWEDISH_TIME_ZONE).toLocalDate();

        return isWeekend(localDate) || localDate.getMonth() == JULY || isPublicHoliday(localDate) || isPublicHoliday(localDate.plusDays(1));
    }

    private boolean isWeekend(LocalDate date) {
        DayOfWeek dayOfWeek = date.getDayOfWeek();
        return dayOfWeek == SATURDAY || dayOfWeek == SUNDAY;
    }

    private boolean isPublicHoliday(LocalDate date) {
        LocalDate easterSunday = getEasterSunday(date.getYear());

        return FIXED_PUBLIC_HOLIDAYS.contains(MonthDay.from(date)) || date.equals(easterSunday.minusDays(2)) || date.equals(easterSunday) || date.equals(easterSunday.plusDays(1)) || date.equals(easterSunday.plusDays(39)) || isMidsummerDay(date) || isAllSaintsDay(date);
    }

    /*
     * Calculate the date of Easter Sunday for a given year using the
     * Meeus/Jones/Butcher algorithm.
     *
     * @param year the year for which to calculate Easter Sunday
     * @return the date of Easter Sunday for the given year
     * https://en.wikipedia.org/wiki/Date_of_Easter
     */
    private LocalDate getEasterSunday(int year) {
        int a = year % 19;
        int b = year / 100;
        int c = year % 100;
        int d = b / 4;
        int e = b % 4;
        int f = (b + 8) / 25;
        int g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4;
        int k = c % 4;
        int l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31;
        int day = (h + l - 7 * m + 114) % 31 + 1;
        return LocalDate.of(year, month, day);
    }

    private boolean isMidsummerDay(LocalDate date) {
        return date.getMonth() == JUNE && date.getDayOfWeek() == SATURDAY && date.getDayOfMonth() >= 20 && date.getDayOfMonth() <= 26;
    }

    private boolean isAllSaintsDay(LocalDate date) {
        return date.getMonth() == NOVEMBER && date.getDayOfWeek() == SATURDAY && date.getDayOfMonth() <= 7;
    }
}