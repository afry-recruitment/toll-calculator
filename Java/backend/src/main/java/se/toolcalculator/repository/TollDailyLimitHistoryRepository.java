package se.toolcalculator.repository;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.repository.entity.TollDailyLimitHistory;
import java.time.LocalDate;
import java.util.Optional;

public interface TollDailyLimitHistoryRepository extends JpaRepository<TollDailyLimitHistory, LocalDate> {
    Optional<TollDailyLimitHistory> findFirstByEffectiveDateLessThanEqualOrderByEffectiveDateDesc(LocalDate date);
}
