package se.toolcalculator.persistence;

import org.springframework.data.jpa.repository.JpaRepository;
import se.toolcalculator.persistence.entity.TollSettings;
import org.springframework.data.jpa.repository.Lock;
import org.springframework.data.jpa.repository.Query;
import java.util.Optional;

import static jakarta.persistence.LockModeType.PESSIMISTIC_WRITE;

public interface TollSettingsRepository extends JpaRepository<TollSettings, Long> {
    @Lock(PESSIMISTIC_WRITE)
    @Query("select s from TollSettings s where s.id = 1")
    Optional<TollSettings> lockSettings();
}
