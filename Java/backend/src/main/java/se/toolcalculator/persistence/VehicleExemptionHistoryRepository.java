package se.toolcalculator.persistence;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.persistence.entity.VehicleExemptionHistory;
import se.toolcalculator.domain.VehicleType;
import java.time.Instant;
import java.util.Optional;

public interface VehicleExemptionHistoryRepository extends JpaRepository<VehicleExemptionHistory, Long> {
    Optional<VehicleExemptionHistory> findFirstByVehicleTypeAndValidFromLessThanEqualOrderByValidFromDescIdDesc(
            VehicleType type, Instant time);
}
