package se.toolcalculator.repository;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.repository.entity.RegisteredVehicle;

import java.util.Optional;

public interface RegisteredVehicleRepository extends JpaRepository<RegisteredVehicle, Long> {
    Optional<RegisteredVehicle> findByRegistrationNumber(String registrationNumber);

    boolean existsByRegistrationNumber(String registrationNumber);
}
