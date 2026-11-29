package se.toolcalculator.persistence;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.persistence.entity.VehicleTypeExemption;
import se.toolcalculator.domain.VehicleType;

public interface VehicleTypeExemptionRepository extends JpaRepository<VehicleTypeExemption, VehicleType> {
}
