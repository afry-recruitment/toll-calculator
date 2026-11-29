package se.toolcalculator.persistence;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.persistence.entity.RegisteredVehicle;

import java.util.Optional;

public interface RegisteredVehicleRepository extends JpaRepository<RegisteredVehicle, Long> {
    Optional<RegisteredVehicle> findByRegistrationNumber(String registrationNumber);

    boolean existsByRegistrationNumber(String registrationNumber);
}
