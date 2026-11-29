package se.toolcalculator.persistence.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import se.toolcalculator.domain.TollFeePeriodRule;

import java.time.LocalTime;
import java.time.Instant;

import static jakarta.persistence.GenerationType.IDENTITY;

@Entity
@Table(name = "toll_fee_period")
public class TollFeePeriod {
    @Id
    @GeneratedValue(strategy = IDENTITY)
    private Long id;

    @Column(name = "start_time", nullable = false)
    private LocalTime startTime;

    @Column(name = "stop_time", nullable = false)
    private LocalTime stopTime;

    @Column(nullable = false)
    private int fee;

    @Column(name = "created_at")
    private Instant createdAt;

    @Column(name = "valid_from", nullable = false)
    private Instant validFrom;

    @Column(name = "archived_at")
    private Instant archivedAt;

    protected TollFeePeriod() {
    }

    public TollFeePeriod(LocalTime startTime, LocalTime stopTime, int fee, Instant createdAt) {
        this.startTime = startTime;
        this.stopTime = stopTime;
        this.fee = fee;
        this.createdAt = createdAt;
        this.validFrom = createdAt;
    }

    public Long getId() {
        return id;
    }

    public LocalTime getStartTime() {
        return startTime;
    }

    public LocalTime getStopTime() {
        return stopTime;
    }

    public int getFee() {
        return fee;
    }

    public Instant getCreatedAt() {
        return createdAt;
    }

    public Instant getValidFrom() {
        return validFrom;
    }

    public Instant getArchivedAt() {
        return archivedAt;
    }

    public void archive(Instant time) {
        this.archivedAt = time;
    }

    public boolean appliesAt(Instant time) {
        return !time.isBefore(validFrom) && (archivedAt == null || time.isBefore(archivedAt));
    }

    public TollFeePeriodRule toRule() {
        return new TollFeePeriodRule(startTime, stopTime, fee);
    }
}
