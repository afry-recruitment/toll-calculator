package se.toolcalculator.persistence.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import java.time.LocalDate;

@Entity
@Table(name = "toll_daily_limit_history")
public class TollDailyLimitHistory {
    @Id
    @Column(name = "effective_date")
    private LocalDate effectiveDate;

    @Column(name = "max_daily_fee", nullable = false)
    private int maxDailyFee;

    protected TollDailyLimitHistory() {
    }

    public TollDailyLimitHistory(LocalDate effectiveDate, int maxDailyFee) {
        this.effectiveDate = effectiveDate;
        this.maxDailyFee = maxDailyFee;
    }

    public int getMaxDailyFee() {
        return maxDailyFee;
    }
}
