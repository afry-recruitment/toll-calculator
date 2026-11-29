package se.toolcalculator.repository;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.repository.entity.TollFeePeriod;

import java.util.List;

public interface TollFeePeriodRepository extends JpaRepository<TollFeePeriod, Long> {
    List<TollFeePeriod> findAllByOrderByStartTimeAsc();

    List<TollFeePeriod> findByArchivedAtIsNullOrderByStartTimeAsc();
}
