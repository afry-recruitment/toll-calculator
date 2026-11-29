package se.toolcalculator.persistence.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;

@Entity
@Table(name = "toll_settings")
public class TollSettings {
    @Id
    private Long id;

    @Column(name = "max_daily_fee", nullable = false)
    private int maxDailyFee;

    protected TollSettings() {
    }

    public TollSettings(int maxDailyFee) {
        this.id = 1L;
        this.maxDailyFee = maxDailyFee;
    }

    public int getMaxDailyFee() {
        return maxDailyFee;
    }

    public void setMaxDailyFee(int maxDailyFee) {
        this.maxDailyFee = maxDailyFee;
    }
}
