package se.toolcalculator.persistence;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.persistence.entity.VehiclePassage;

import java.util.List;
import java.util.Optional;
import java.time.LocalDateTime;

public interface VehiclePassageRepository extends JpaRepository<VehiclePassage, Long> {
    List<VehiclePassage> findByVehicleIdOrderByPassageTimeAscIdAsc(Long vehicleId);

    Optional<VehiclePassage> findByIdAndVehicleId(Long id, Long vehicleId);

    List<VehiclePassage> findByVehicleIdAndPassageTimeGreaterThanEqualAndPassageTimeLessThanOrderByPassageTimeAscIdAsc(
            Long vehicleId, LocalDateTime start, LocalDateTime end);
}
