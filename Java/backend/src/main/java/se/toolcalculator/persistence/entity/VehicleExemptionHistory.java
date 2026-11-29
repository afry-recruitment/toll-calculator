package se.toolcalculator.persistence.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Enumerated;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import se.toolcalculator.domain.VehicleType;
import java.time.Instant;

import static jakarta.persistence.EnumType.STRING;
import static jakarta.persistence.GenerationType.IDENTITY;

@Entity
@Table(name = "vehicle_exemption_history")
public class VehicleExemptionHistory {
    @Id
    @GeneratedValue(strategy = IDENTITY)
    private Long id;

    @Enumerated(STRING)
    @Column(name = "vehicle_type", nullable = false, length = 20)
    private VehicleType vehicleType;

    @Column(name = "valid_from", nullable = false)
    private Instant validFrom;

    @Column(name = "toll_free", nullable = false)
    private boolean tollFree;

    protected VehicleExemptionHistory() {
    }

    public VehicleExemptionHistory(VehicleType vehicleType, Instant validFrom, boolean tollFree) {
        this.vehicleType = vehicleType;
        this.validFrom = validFrom;
        this.tollFree = tollFree;
    }

    public boolean isTollFree() {
        return tollFree;
    }
}
