package se.toolcalculator.persistence.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Enumerated;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import se.toolcalculator.domain.VehicleType;

import static jakarta.persistence.EnumType.STRING;

@Entity
@Table(name = "vehicle_type_exemption")
public class VehicleTypeExemption {
    @Id
    @Enumerated(STRING)
    @Column(name = "vehicle_type", length = 20)
    private VehicleType vehicleType;

    @Column(name = "toll_free", nullable = false)
    private boolean tollFree;

    protected VehicleTypeExemption() {
    }

    public VehicleType getVehicleType() {
        return vehicleType;
    }

    public boolean isTollFree() {
        return tollFree;
    }

    public void setTollFree(boolean tollFree) {
        this.tollFree = tollFree;
    }
}
