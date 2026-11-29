package se.toolcalculator.persistence.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Enumerated;
import jakarta.persistence.GeneratedValue;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import se.toolcalculator.domain.VehicleType;

import static jakarta.persistence.EnumType.STRING;
import static jakarta.persistence.GenerationType.IDENTITY;

@Entity
@Table(name = "registered_vehicle")
public class RegisteredVehicle {
    @Id
    @GeneratedValue(strategy = IDENTITY)
    private Long id;

    @Column(name = "registration_number", nullable = false, unique = true, length = 12)
    private String registrationNumber;

    @Enumerated(STRING)
    @Column(name = "vehicle_type", nullable = false, length = 20)
    private VehicleType vehicleType;

    protected RegisteredVehicle() {
    }

    public RegisteredVehicle(String registrationNumber, VehicleType vehicleType) {
        this.registrationNumber = registrationNumber;
        this.vehicleType = vehicleType;
    }

    public Long getId() {
        return id;
    }

    public String getRegistrationNumber() {
        return registrationNumber;
    }

    public VehicleType getVehicleType() {
        return vehicleType;
    }
}
