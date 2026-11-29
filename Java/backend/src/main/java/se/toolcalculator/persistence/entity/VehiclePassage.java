package se.toolcalculator.persistence.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.Id;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.ManyToOne;
import jakarta.persistence.Table;

import java.time.LocalDateTime;

import static jakarta.persistence.FetchType.LAZY;
import static jakarta.persistence.GenerationType.IDENTITY;

@Entity
@Table(name = "vehicle_passage")
public class VehiclePassage {
    @Id
    @GeneratedValue(strategy = IDENTITY)
    private Long id;

    @ManyToOne(fetch = LAZY, optional = false)
    @JoinColumn(name = "vehicle_id", nullable = false)
    private RegisteredVehicle vehicle;

    @Column(name = "passage_time", nullable = false)
    private LocalDateTime passageTime;

    protected VehiclePassage() {
    }

    public VehiclePassage(RegisteredVehicle vehicle, LocalDateTime passageTime) {
        this.vehicle = vehicle;
        this.passageTime = passageTime;
    }

    public Long getId() {
        return id;
    }

    public LocalDateTime getPassageTime() {
        return passageTime;
    }
}
