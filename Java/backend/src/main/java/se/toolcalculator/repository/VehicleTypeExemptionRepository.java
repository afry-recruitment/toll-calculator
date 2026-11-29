package se.toolcalculator.repository;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.repository.entity.VehicleTypeExemption;
import se.toolcalculator.domain.VehicleType;

public interface VehicleTypeExemptionRepository extends JpaRepository<VehicleTypeExemption, VehicleType> {
}
